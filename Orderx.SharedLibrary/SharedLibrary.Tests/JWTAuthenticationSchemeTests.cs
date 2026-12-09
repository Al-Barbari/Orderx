using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SharedLibrary.DependencyInjection;

namespace SharedLibrary.Tests;

public class JWTAuthenticationSchemeTests
{
    [Fact]
    public void AddJWTAuthenticationScheme_ConfiguresLifetimeValidation()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT:Key"] = "super-secret-signing-key-at-least-32-chars-long",
                ["JWT:Issuer"] = "Orderx.Auth",
                ["JWT:Audience"] = "Orderx.Clients"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddJWTAuthenticationScheme(config);
        using var provider = services.BuildServiceProvider();

        var optionsMonitor = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>();
        var options = optionsMonitor.Get(JwtBearerDefaults.AuthenticationScheme);

        Assert.True(options.TokenValidationParameters.ValidateLifetime);
        Assert.True(options.TokenValidationParameters.ValidateIssuer);
        Assert.True(options.TokenValidationParameters.ValidateAudience);
        Assert.True(options.TokenValidationParameters.ValidateIssuerSigningKey);
    }

    [Theory]
    [InlineData(null, "Orderx.Auth", "Orderx.Clients")]
    [InlineData("super-secret-signing-key-at-least-32-chars-long", null, "Orderx.Clients")]
    [InlineData("super-secret-signing-key-at-least-32-chars-long", "Orderx.Auth", null)]
    public void AddJWTAuthenticationScheme_MissingConfig_ThrowsInvalidOperationException(
        string? key, string? issuer, string? audience)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT:Key"] = key,
                ["JWT:Issuer"] = issuer,
                ["JWT:Audience"] = audience
            })
            .Build();
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() => services.AddJWTAuthenticationScheme(config));
    }
}
