using Microsoft.EntityFrameworkCore;
using Order.Application.DTOs;
using Order.Application.Interfaces;
using Order.Application.Services;
using Order.Infrastructure.Data;
using Order.Infrastructure.Repositories;
using DomainOrder = Order.Domain.Entities.Order;

namespace Order.Tests;

public class OrderServiceTests
{
    private sealed class StubFoodItemClient(Dictionary<int, FoodItemSummaryDTO> items) : IFoodItemClient
    {
        public Task<FoodItemSummaryDTO?> GetFoodItemAsync(int foodItemId, CancellationToken cancellationToken = default)
            => Task.FromResult(items.GetValueOrDefault(foodItemId));
    }

    private static OrderDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new OrderDbContext(options);
    }

    [Fact]
    public async Task PlaceOrderAsync_ValidFoodItemAndStock_CreatesOrderWithCalculatedTotal()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        var client = new StubFoodItemClient(new Dictionary<int, FoodItemSummaryDTO>
        {
            [1] = new(1, "Pizza", 10, 12.50m)
        });
        var service = new OrderService(repo, client);

        var response = await service.PlaceOrderAsync(new OrderDTO(0, 1, 100, 3));

        Assert.Equal("Success", response.Status);
        var orders = (await repo.GetOrdersByClientIdAsync(100)).ToList();
        Assert.Single(orders);
        Assert.Equal(37.50m, orders[0].TotalPrice);
    }

    [Fact]
    public async Task PlaceOrderAsync_MissingFoodItem_ReturnsError()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        var service = new OrderService(repo, new StubFoodItemClient(new()));

        var response = await service.PlaceOrderAsync(new OrderDTO(0, 999, 100, 1));

        Assert.Equal("Error", response.Status);
    }

    [Fact]
    public async Task PlaceOrderAsync_InsufficientQuantity_ReturnsError()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        var client = new StubFoodItemClient(new Dictionary<int, FoodItemSummaryDTO>
        {
            [1] = new(1, "Pizza", 2, 12.50m)
        });
        var service = new OrderService(repo, client);

        var response = await service.PlaceOrderAsync(new OrderDTO(0, 1, 100, 5));

        Assert.Equal("Error", response.Status);
    }

    [Fact]
    public async Task GetOrderDetailsAsync_ExistingOrder_EnrichesWithFoodItemName()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        var order = new DomainOrder { FoodItemId = 1, ClientId = 100, PurchaseQuantity = 2, UnitPrice = 12.50m };
        await repo.CreateAsync(order);
        var client = new StubFoodItemClient(new Dictionary<int, FoodItemSummaryDTO>
        {
            [1] = new(1, "Pizza", 10, 12.50m)
        });
        var service = new OrderService(repo, client);

        var details = await service.GetOrderDetailsAsync(order.Id);

        Assert.NotNull(details);
        Assert.Equal("Pizza", details!.FoodItemName);
        Assert.Equal(25.00m, details.TotalPrice);
    }

    [Fact]
    public async Task UpdateOrderAsync_PreservesStatusAndRecalculatesTotalPrice()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        var order = new DomainOrder { FoodItemId = 1, ClientId = 100, PurchaseQuantity = 2, UnitPrice = 12.50m, Status = "Confirmed" };
        await repo.CreateAsync(order);
        var client = new StubFoodItemClient(new Dictionary<int, FoodItemSummaryDTO>
        {
            [1] = new(1, "Pizza", 10, 15.00m)
        });
        var service = new OrderService(repo, client);

        var response = await service.UpdateOrderAsync(new OrderDTO(order.Id, 1, 100, 4));

        Assert.Equal("Success", response.Status);
        var updated = await repo.FindByIdAsync(order.Id);
        Assert.Equal(60.00m, updated!.TotalPrice);
        Assert.Equal(15.00m, updated.UnitPrice);
        Assert.Equal("Confirmed", updated.Status);
    }

    [Fact]
    public async Task GetOrderDetailsAsync_MissingFoodItem_ReturnsUnavailableName()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        var order = new DomainOrder { FoodItemId = 999, ClientId = 100, PurchaseQuantity = 1, UnitPrice = 10m };
        await repo.CreateAsync(order);
        var service = new OrderService(repo, new StubFoodItemClient(new()));

        var details = await service.GetOrderDetailsAsync(order.Id);

        Assert.NotNull(details);
        Assert.Equal("Unavailable", details!.FoodItemName);
    }
}
