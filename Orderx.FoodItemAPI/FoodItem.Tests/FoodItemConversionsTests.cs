using FoodItem.Application.DTOs.Conversions;
using FoodItem.Application.DTOs;
using DomainFoodItem = FoodItem.Domain.Entities.FoodItem;

namespace FoodItem.Tests;

public class FoodItemConversionsTests
{
    [Fact]
    public void ToEntity_MapsDtoToEntity()
    {
        var dto = new FoodItemDTO(1, "Margherita Pizza", 10, 12.50m);

        var entity = FoodItemConversions.ToEntity(dto);

        Assert.Equal(1, entity.Id);
        Assert.Equal("Margherita Pizza", entity.Name);
        Assert.Equal(10, entity.Quantity);
        Assert.Equal(12.50m, entity.Price);
    }

    [Fact]
    public void FromEntity_SingleEntity_ReturnsDtoAndNullList()
    {
        var entity = new DomainFoodItem { Id = 2, Name = "Burger", Quantity = 5, Price = 8.99m };

        var (single, list) = FoodItemConversions.FromEntity(entity, null);

        Assert.NotNull(single);
        Assert.Null(list);
        Assert.Equal(2, single!.Id);
        Assert.Equal("Burger", single.Name);
        Assert.Equal(5, single.Quantity);
        Assert.Equal(8.99m, single.Price);
    }

    [Fact]
    public void FromEntity_Collection_ReturnsDtoListAndNullSingle()
    {
        var entities = new List<DomainFoodItem>
        {
            new() { Id = 1, Name = "Pizza", Quantity = 3, Price = 12m },
            new() { Id = 2, Name = "Pasta", Quantity = 4, Price = 10m }
        };

        var (single, list) = FoodItemConversions.FromEntity(null, entities);

        Assert.Null(single);
        Assert.NotNull(list);
        var items = list!.ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal("Pizza", items[0].Name);
        Assert.Equal("Pasta", items[1].Name);
    }

    [Fact]
    public void FromEntity_BothProvided_ThrowsArgumentException()
    {
        var entity = new DomainFoodItem { Id = 1, Name = "Pizza", Quantity = 1, Price = 10m };
        Assert.Throws<ArgumentException>(() => FoodItemConversions.FromEntity(entity, [entity]));
    }
}
