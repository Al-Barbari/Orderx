using DomainFoodItem = FoodItem.Domain.Entities.FoodItem;

namespace FoodItem.Application.DTOs.Conversions
{
    public static class FoodItemConversions
    {
        public static DomainFoodItem ToEntity(FoodItemDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            return new()
            {
                Id = dto.Id,
                Name = dto.Name,
                Quantity = dto.Quantity,
                Price = dto.Price
            };
        }

        public static (FoodItemDTO?, IEnumerable<FoodItemDTO>?) FromEntity(
            DomainFoodItem? foodItem,
            IEnumerable<DomainFoodItem>? foodItems)
        {
            if (foodItem is not null && foodItems is not null)
                throw new ArgumentException("Provide either a single entity or a collection, not both.");

            if (foodItem is not null)
            {
                var singleDto = new FoodItemDTO(
                    foodItem.Id,
                    foodItem.Name ?? string.Empty,
                    foodItem.Quantity,
                    foodItem.Price);
                return (singleDto, null);
            }

            if (foodItems is not null)
            {
                var listDtos = foodItems.Select(f => new FoodItemDTO(
                    f.Id,
                    f.Name ?? string.Empty,
                    f.Quantity,
                    f.Price)).ToList();
                return (null, listDtos);
            }

            return (null, null);
        }
    }
}
