using Authentication.API.Data;
using Authentication.API.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Authentication.Tests;

public class AuthApiFactory : WebApplicationFactory<Program>
{
    public const string JwtKey = "super-secret-signing-key-at-least-32-chars-long";
    public const string JwtIssuer = "Orderx.Auth";
    public const string JwtAudience = "Orderx.Clients";
    private readonly string _dbName = $"AuthTestDb_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:OrderxDatabase", "Server=localhost;Database=OrderxAuthTest;Trusted_Connection=True;");
        builder.UseSetting("JWT:Key", JwtKey);
        builder.UseSetting("JWT:Issuer", JwtIssuer);
        builder.UseSetting("JWT:Audience", JwtAudience);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<AuthDbContext>));
            services.RemoveAll(typeof(DbContextOptions));
            var inMemoryServiceProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();
            services.AddDbContext<AuthDbContext>(options =>
                options.UseInMemoryDatabase(_dbName)
                       .UseInternalServiceProvider(inMemoryServiceProvider));
        });
    }
}

public class AuthControllerIntegrationTests : IClassFixture<AuthApiFactory>
{
    private readonly AuthApiFactory _factory;

    public AuthControllerIntegrationTests(AuthApiFactory factory)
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
    public async Task Login_WithoutGatewayGuard_Returns503()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDTO("a@b.com", "Pass123!"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task RegisterLoginAndGetUser_WorksEndToEnd()
    {
        var client = CreateGatewayClient();

        // Register
        var registerDto = new RegisterUserDTO("Aboud", "aboud@orderx.dev", "StrongPass123!", "User");
        var regResp = await client.PostAsJsonAsync("/api/auth/register", registerDto);
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);

        // Duplicate register -> 409
        var dupResp = await client.PostAsJsonAsync("/api/auth/register", registerDto);
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        // Wrong password -> 401
        var badLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginDTO("aboud@orderx.dev", "WrongPass!"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

        // Login -> 200 with JWT
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginDTO("aboud@orderx.dev", "StrongPass123!"));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var loginResult = await loginResp.Content.ReadFromJsonAsync<AuthTokenDTO>();
        Assert.NotNull(loginResult);
        Assert.False(string.IsNullOrWhiteSpace(loginResult!.Token));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(loginResult.Token);
        Assert.Equal(AuthApiFactory.JwtIssuer, jwt.Issuer);

        // Get user without JWT -> 401
        var unauthGet = await client.GetAsync($"/api/auth/{loginResult.UserId}");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthGet.StatusCode);

        // Get user with JWT -> 200
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginResult.Token);
        var userResp = await client.GetFromJsonAsync<UserProfileDTO>($"/api/auth/{loginResult.UserId}");
        Assert.NotNull(userResp);
        Assert.Equal("Aboud", userResp!.Name);
        Assert.Equal("aboud@orderx.dev", userResp.Email);
    }
}
