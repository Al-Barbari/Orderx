using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Order.Application.Interfaces;
using Order.Application.Services;
using Order.Infrastructure.Clients;
using Order.Infrastructure.Data;
using Order.Infrastructure.Repositories;
using SharedLibrary.DependencyInjection;

namespace Order.Infrastructure.DependencyInjection
{
    public static class ServiceContainer
    {
        public static IServiceCollection AddInfrastructureService(this IServiceCollection services, IConfiguration config)
        {
            SharedServiceContainer.AddSharedServices<OrderDbContext>(services, config, config["MySerilog:FileName"] ?? "OrderAPI");
            services.AddScoped<IOrder, OrderRepository>();
            services.AddScoped<IOrderService, OrderService>();

            var foodItemBaseUrl = config["Services:FoodItemApiUrl"] ?? "http://localhost:5001";
            services.AddHttpClient<IFoodItemClient, FoodItemHttpClient>(client =>
            {
                client.BaseAddress = new Uri(foodItemBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(5);
            });

            return services;
        }

        public static IApplicationBuilder UseInfrastructurePolicy(this IApplicationBuilder app)
        {
            SharedServiceContainer.UseSharedServices(app);
            return app;
        }
    }
}
