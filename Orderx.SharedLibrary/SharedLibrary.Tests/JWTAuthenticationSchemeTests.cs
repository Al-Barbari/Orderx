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

    [Fact]
    public void AddJWTAuthenticationScheme_MissingKey_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() => services.AddJWTAuthenticationScheme(config));
    }
}
