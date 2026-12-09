using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Order.Application.DTOs;
using Order.Application.Interfaces;
using Order.Infrastructure.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;

namespace Order.Tests;

public class OrderApiFactory : WebApplicationFactory<Program>
{
    public const string JwtKey = "super-secret-signing-key-at-least-32-chars-long";
    public const string JwtIssuer = "Orderx.Auth";
    public const string JwtAudience = "Orderx.Clients";
    private readonly string _dbName = $"OrderTestDb_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:OrderxDatabase", "Server=localhost;Database=OrderxOrderTest;Trusted_Connection=True;");
        builder.UseSetting("JWT:Key", JwtKey);
        builder.UseSetting("JWT:Issuer", JwtIssuer);
        builder.UseSetting("JWT:Audience", JwtAudience);
        builder.UseSetting("Services:FoodItemApiUrl", "http://localhost:5001");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<OrderDbContext>));
            services.RemoveAll(typeof(DbContextOptions));
            var inMemoryServiceProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();
            services.AddDbContext<OrderDbContext>(options =>
                options.UseInMemoryDatabase(_dbName)
                       .UseInternalServiceProvider(inMemoryServiceProvider));

            services.RemoveAll(typeof(IFoodItemClient));
            services.AddSingleton<IFoodItemClient>(new StubFoodItemClient());
        });
    }

    private sealed class StubFoodItemClient : IFoodItemClient
    {
        public Task<FoodItemSummaryDTO?> GetFoodItemAsync(int foodItemId, CancellationToken cancellationToken = default)
            => Task.FromResult<FoodItemSummaryDTO?>(foodItemId == 1 ? new(1, "Shawarma", 50, 9.50m) : null);
    }
}

public class OrdersControllerIntegrationTests : IClassFixture<OrderApiFactory>
{
    private readonly OrderApiFactory _factory;

    public OrdersControllerIntegrationTests(OrderApiFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateGatewayClient(bool authenticated = true)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Api-Gateway-Guard", "true");
        if (authenticated)
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", GenerateTestJwt());
        }
        return client;
    }

    private static string GenerateTestJwt()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(OrderApiFactory.JwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: OrderApiFactory.JwtIssuer,
            audience: OrderApiFactory.JwtAudience,
            claims: [new Claim(ClaimTypes.NameIdentifier, "42"), new Claim(ClaimTypes.Role, "User")],
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task GetOrders_WithoutGatewayGuard_Returns503()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task GetOrders_WithoutJwt_Returns401()
    {
        var client = CreateGatewayClient(authenticated: false);
        var response = await client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OrderLifecycle_WithGatewayGuardAndJwt_WorksEndToEnd()
    {
        var client = CreateGatewayClient();

        // Create
        var createResp = await client.PostAsJsonAsync("/api/orders", new OrderDTO(0, 1, 42, 2));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        // Missing FoodItem -> 400
        var missingFoodResp = await client.PostAsJsonAsync("/api/orders", new OrderDTO(0, 999, 42, 1));
        Assert.Equal(HttpStatusCode.BadRequest, missingFoodResp.StatusCode);

        // Get by client
        var clientOrders = await client.GetFromJsonAsync<List<OrderDTO>>("/api/orders/client/42");
        Assert.NotNull(clientOrders);
        var created = Assert.Single(clientOrders!);

        // Get details
        var details = await client.GetFromJsonAsync<OrderDetailsDTO>($"/api/orders/details/{created.Id}");
        Assert.NotNull(details);
        Assert.Equal("Shawarma", details!.FoodItemName);
        Assert.Equal(19.00m, details.TotalPrice);

        // Update
        var updateResp = await client.PutAsJsonAsync("/api/orders", new OrderDTO(created.Id, 1, 42, 4));
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var updatedDetails = await client.GetFromJsonAsync<OrderDetailsDTO>($"/api/orders/details/{created.Id}");
        Assert.NotNull(updatedDetails);
        Assert.Equal(38.00m, updatedDetails!.TotalPrice);

        // Cross-client IDOR check -> 403 Forbidden
        var otherClientResp = await client.GetAsync("/api/orders/client/999");
        Assert.Equal(HttpStatusCode.Forbidden, otherClientResp.StatusCode);

        // Delete
        var deleteResp = await client.DeleteAsync($"/api/orders/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);
    }
}
