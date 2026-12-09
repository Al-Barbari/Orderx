using FoodItem.Application.DTOs;
using FoodItem.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;

namespace FoodItem.Tests;

public class FoodItemApiFactory : WebApplicationFactory<Program>
{
    public const string JwtKey = "super-secret-signing-key-at-least-32-chars-long";
    public const string JwtIssuer = "Orderx.Auth";
    public const string JwtAudience = "Orderx.Clients";
    private readonly string _dbName = $"FoodItemTestDb_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:OrderxDatabase", "Server=localhost;Database=OrderxTest;Trusted_Connection=True;");
        builder.UseSetting("JWT:Key", JwtKey);
        builder.UseSetting("JWT:Issuer", JwtIssuer);
        builder.UseSetting("JWT:Audience", JwtAudience);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<FoodItemDbContext>));
            services.RemoveAll(typeof(DbContextOptions));
            var inMemoryServiceProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();
            services.AddDbContext<FoodItemDbContext>(options =>
                options.UseInMemoryDatabase(_dbName)
                       .UseInternalServiceProvider(inMemoryServiceProvider));
        });
    }
}

public class FoodItemControllerIntegrationTests : IClassFixture<FoodItemApiFactory>
{
    private readonly FoodItemApiFactory _factory;

    public FoodItemControllerIntegrationTests(FoodItemApiFactory factory)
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
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(FoodItemApiFactory.JwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: FoodItemApiFactory.JwtIssuer,
            audience: FoodItemApiFactory.JwtAudience,
            claims: [new Claim(ClaimTypes.Name, "test-admin"), new Claim(ClaimTypes.Role, "Admin")],
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task GetAll_WithoutGatewayGuard_Returns503()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/fooditems");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutJwtToken_Returns401()
    {
        var client = CreateGatewayClient(authenticated: false);
        var response = await client.PostAsJsonAsync("/api/fooditems", new FoodItemDTO(0, "Falafel", 10, 5.00m));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CrudLifecycle_WithGatewayGuardAndJwt_WorksEndToEnd()
    {
        var client = CreateGatewayClient();

        // Create
        var createDto = new FoodItemDTO(0, "Shawarma", 15, 9.50m);
        var createResp = await client.PostAsJsonAsync("/api/fooditems", createDto);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<FoodItemDTO>();
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);

        // Duplicate Create -> 409 Conflict
        var dupResp = await client.PostAsJsonAsync("/api/fooditems", createDto);
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // Get All
        var items = await client.GetFromJsonAsync<List<FoodItemDTO>>("/api/fooditems");
        Assert.NotNull(items);
        Assert.Contains(items!, i => i.Id == created.Id);

        // Get By Id
        var fetched = await client.GetFromJsonAsync<FoodItemDTO>($"/api/fooditems/{created.Id}");
        Assert.NotNull(fetched);
        Assert.Equal(9.50m, fetched!.Price);

        // Update
        var updateResp = await client.PutAsJsonAsync("/api/fooditems", new FoodItemDTO(created.Id, "Chicken Shawarma", 20, 10.50m));
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var updated = await client.GetFromJsonAsync<FoodItemDTO>($"/api/fooditems/{created.Id}");
        Assert.Equal("Chicken Shawarma", updated!.Name);

        // Delete
        var deleteResp = await client.DeleteAsync($"/api/fooditems/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);

        var afterDelete = await client.GetAsync($"/api/fooditems/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task UpdateAndDelete_NonExistentId_Returns404()
    {
        var client = CreateGatewayClient();

        var updateResp = await client.PutAsJsonAsync("/api/fooditems", new FoodItemDTO(99999, "Ghost", 1, 1.00m));
        Assert.Equal(HttpStatusCode.NotFound, updateResp.StatusCode);

        var deleteResp = await client.DeleteAsync("/api/fooditems/99999");
        Assert.Equal(HttpStatusCode.NotFound, deleteResp.StatusCode);
    }

    [Fact]
    public async Task Create_InvalidDto_Returns400()
    {
        var client = CreateGatewayClient();
        var invalidDto = new FoodItemDTO(0, "", 0, -5m);

        var response = await client.PostAsJsonAsync("/api/fooditems", invalidDto);
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"Expected 400, got {(int)response.StatusCode}: {body}");
    }
}
