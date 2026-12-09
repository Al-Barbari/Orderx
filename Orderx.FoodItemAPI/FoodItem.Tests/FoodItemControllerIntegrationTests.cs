using FoodItem.Application.DTOs;
using FoodItem.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;

namespace FoodItem.Tests;

public class FoodItemApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"FoodItemTestDb_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:OrderxDatabase"] = "Server=localhost;Database=OrderxTest;Trusted_Connection=True;",
                ["JWT:Key"] = "super-secret-signing-key-at-least-32-chars-long",
                ["JWT:Issuer"] = "Orderx.Auth",
                ["JWT:Audience"] = "Orderx.Clients"
            });
        });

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

    private HttpClient CreateGatewayClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Api-Gateway-Guard", "true");
        return client;
    }

    [Fact]
    public async Task GetAll_WithoutGatewayGuard_Returns503()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/fooditems");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task CrudLifecycle_WithGatewayGuard_WorksEndToEnd()
    {
        var client = CreateGatewayClient();

        // Create
        var createDto = new FoodItemDTO(0, "Shawarma", 15, 9.50m);
        var createResp = await client.PostAsJsonAsync("/api/fooditems", createDto);
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        // Get All
        var items = await client.GetFromJsonAsync<List<FoodItemDTO>>("/api/fooditems");
        Assert.NotNull(items);
        var created = Assert.Single(items!, i => i.Name == "Shawarma");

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
    public async Task Create_InvalidDto_Returns400()
    {
        var client = CreateGatewayClient();
        var invalidDto = new FoodItemDTO(0, "", 0, -5m);

        var response = await client.PostAsJsonAsync("/api/fooditems", invalidDto);
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"Expected 400, got {(int)response.StatusCode}: {body}");
    }
}
