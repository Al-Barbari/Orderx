using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace SharedLibrary.DependencyInjection
{
    public static class JWTAuthenticationScheme
    {
        public static IServiceCollection AddJWTAuthenticationScheme(this IServiceCollection services, IConfiguration config)
        {
            var jwtKey = config.GetSection("JWT:Key").Value;
            var issuer = config.GetSection("JWT:Issuer").Value;
            var audience = config.GetSection("JWT:Audience").Value;

            if (string.IsNullOrWhiteSpace(jwtKey))
                throw new InvalidOperationException("JWT:Key configuration is missing.");
            if (string.IsNullOrWhiteSpace(issuer))
                throw new InvalidOperationException("JWT:Issuer configuration is missing.");
            if (string.IsNullOrWhiteSpace(audience))
                throw new InvalidOperationException("JWT:Audience configuration is missing.");

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer("Bearer", options =>
                {
                    var key = Encoding.UTF8.GetBytes(jwtKey);

                    options.RequireHttpsMetadata = false;
                    options.SaveToken = true;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidAudience = audience,
                        ValidIssuer = issuer,
                        IssuerSigningKey = new SymmetricSecurityKey(key)
                    };
                });

            return services;
        }
    }
}
