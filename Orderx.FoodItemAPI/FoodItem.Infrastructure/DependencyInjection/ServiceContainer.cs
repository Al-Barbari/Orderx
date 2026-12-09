using FoodItem.Application.Interfaces;
using FoodItem.Infrastructure.Data;
using FoodItem.Infrastructure.Repositories;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SharedLibrary.DependencyInjection;

namespace FoodItem.Infrastructure.DependencyInjection
{
    public static class ServiceContainer
    {
        public static IServiceCollection AddInfrastructureService(this IServiceCollection services, IConfiguration config)
        {
            SharedServiceContainer.AddSharedServices<FoodItemDbContext>(services, config, config["MySerilog:FileName"] ?? "FoodItemAPI");
            services.AddScoped<IFoodItem, FoodItemRepository>();
            return services;
        }

        public static IApplicationBuilder UseInfrastructurePolicy(this IApplicationBuilder app)
        {
            SharedServiceContainer.UseSharedServices(app);
            return app;
        }
    }
}
