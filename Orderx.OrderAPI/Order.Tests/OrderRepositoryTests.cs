using Microsoft.EntityFrameworkCore;
using Order.Infrastructure.Data;
using Order.Infrastructure.Repositories;
using DomainOrder = Order.Domain.Entities.Order;

namespace Order.Tests;

public class OrderRepositoryTests
{
    private static OrderDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new OrderDbContext(options);
    }

    [Fact]
    public async Task CreateAsync_ValidOrder_PersistsAndReturnsSuccess()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        var order = new DomainOrder { FoodItemId = 1, ClientId = 10, PurchaseQuantity = 2, UnitPrice = 12.50m };

        var response = await repo.CreateAsync(order);

        Assert.Equal("Success", response.Status);
        Assert.Single(context.Orders);
        Assert.Equal(25.00m, order.TotalPrice);
    }

    [Fact]
    public async Task GetOrdersByClientIdAsync_ReturnsOnlyMatchingClientOrders()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        await repo.CreateAsync(new DomainOrder { FoodItemId = 1, ClientId = 10, PurchaseQuantity = 1, UnitPrice = 5m });
        await repo.CreateAsync(new DomainOrder { FoodItemId = 2, ClientId = 20, PurchaseQuantity = 3, UnitPrice = 4m });

        var client10Orders = (await repo.GetOrdersByClientIdAsync(10)).ToList();

        Assert.Single(client10Orders);
        Assert.Equal(1, client10Orders[0].FoodItemId);
    }

    [Fact]
    public async Task UpdateAsync_ExistingOrder_UpdatesWithoutTrackingConflict()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);
        var order = new DomainOrder { FoodItemId = 1, ClientId = 10, PurchaseQuantity = 2, UnitPrice = 5m };
        await repo.CreateAsync(order);

        var response = await repo.UpdateAsync(new DomainOrder
        {
            Id = order.Id,
            FoodItemId = 1,
            ClientId = 10,
            PurchaseQuantity = 4,
            UnitPrice = 5m,
            Status = "Confirmed"
        });

        Assert.Equal("Success", response.Status);
        var updated = await repo.FindByIdAsync(order.Id);
        Assert.Equal(4, updated!.PurchaseQuantity);
        Assert.Equal(20m, updated.TotalPrice);
        Assert.Equal("Confirmed", updated.Status);
    }

    [Fact]
    public async Task DeleteAsync_MissingOrder_ReturnsError()
    {
        using var context = CreateDbContext();
        var repo = new OrderRepository(context);

        var response = await repo.DeleteAsync(999);

        Assert.Equal("Error", response.Status);
    }
}
