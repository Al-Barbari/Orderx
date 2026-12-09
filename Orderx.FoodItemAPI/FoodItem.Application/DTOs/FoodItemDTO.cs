using System.ComponentModel.DataAnnotations;

namespace FoodItem.Application.DTOs
{
    public record FoodItemDTO(
        int Id,
        [property: Required] string Name,
        [property: Range(1, int.MaxValue)] int Quantity,
        [property: Range(0.01, double.MaxValue), DataType(DataType.Currency)] decimal Price
    );
}
