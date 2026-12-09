using FoodItem.Infrastructure.Data;
using FoodItem.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using DomainFoodItem = FoodItem.Domain.Entities.FoodItem;

namespace FoodItem.Tests;

public class FoodItemRepositoryTests
{
    private static FoodItemDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<FoodItemDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new FoodItemDbContext(options);
    }

    [Fact]
    public async Task CreateAsync_NewItem_ReturnsSuccessAndPersists()
    {
        using var context = CreateDbContext();
        var repo = new FoodItemRepository(context);

        var response = await repo.CreateAsync(new DomainFoodItem { Name = "Tacos", Price = 6.50m, Quantity = 12 });

        Assert.Equal("Success", response.Status);
        Assert.Single(context.FoodItems);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ReturnsError()
    {
        using var context = CreateDbContext();
        var repo = new FoodItemRepository(context);
        await repo.CreateAsync(new DomainFoodItem { Name = "Tacos", Price = 6.50m, Quantity = 12 });

        var response = await repo.CreateAsync(new DomainFoodItem { Name = "Tacos", Price = 7.00m, Quantity = 5 });

        Assert.Equal("Error", response.Status);
    }

    [Fact]
    public async Task FindByIdAsync_ExistingItem_ReturnsEntity()
    {
        using var context = CreateDbContext();
        var repo = new FoodItemRepository(context);
        var entity = new DomainFoodItem { Name = "Sushi", Price = 15.00m, Quantity = 8 };
        await repo.CreateAsync(entity);

        var found = await repo.FindByIdAsync(entity.Id);

        Assert.NotNull(found);
        Assert.Equal("Sushi", found!.Name);
    }

    [Fact]
    public async Task UpdateAsync_ExistingItem_WithoutClear_UpdatesFields()
    {
        using var context = CreateDbContext();
        var repo = new FoodItemRepository(context);
        var entity = new DomainFoodItem { Name = "Salad", Price = 5.00m, Quantity = 4 };
        await repo.CreateAsync(entity);

        var response = await repo.UpdateAsync(new DomainFoodItem
        {
            Id = entity.Id,
            Name = "Caesar Salad",
            Price = 7.50m,
            Quantity = 10
        });

        Assert.Equal("Success", response.Status);
        var updated = await repo.FindByIdAsync(entity.Id);
        Assert.Equal("Caesar Salad", updated!.Name);
        Assert.Equal(7.50m, updated.Price);
        Assert.Equal(10, updated.Quantity);
    }

    [Fact]
    public async Task CreateAsync_NullOrWhitespaceName_ReturnsError()
    {
        using var context = CreateDbContext();
        var repo = new FoodItemRepository(context);

        var response = await repo.CreateAsync(new DomainFoodItem { Name = "  ", Price = 5.00m, Quantity = 1 });

        Assert.Equal("Error", response.Status);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateName_ReturnsError()
    {
        using var context = CreateDbContext();
        var repo = new FoodItemRepository(context);
        var first = new DomainFoodItem { Name = "Pizza", Price = 10m, Quantity = 5 };
        var second = new DomainFoodItem { Name = "Burger", Price = 8m, Quantity = 5 };
        await repo.CreateAsync(first);
        await repo.CreateAsync(second);

        var response = await repo.UpdateAsync(new DomainFoodItem { Id = second.Id, Name = "pizza", Price = 9m, Quantity = 5 });

        Assert.Equal("Error", response.Status);
    }

    [Fact]
    public async Task DeleteAsync_MissingItem_ReturnsError()
    {
        using var context = CreateDbContext();
        var repo = new FoodItemRepository(context);

        var response = await repo.DeleteAsync(999);

        Assert.Equal("Error", response.Status);
    }

    [Fact]
    public async Task DeleteAsync_ExistingItem_RemovesItem()
    {
        using var context = CreateDbContext();
        var repo = new FoodItemRepository(context);
        var entity = new DomainFoodItem { Name = "Ramen", Price = 11.00m, Quantity = 6 };
        await repo.CreateAsync(entity);

        var response = await repo.DeleteAsync(entity.Id);

        Assert.Equal("Success", response.Status);
        Assert.Empty(await repo.GetAllAsync());
    }
}
