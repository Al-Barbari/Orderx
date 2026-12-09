using System.ComponentModel.DataAnnotations;

namespace FoodItem.Application.DTOs
{
    public record FoodItemDTO(
        int Id,
        [Required] string Name,
        [Range(1, int.MaxValue)] int Quantity,
        [Range(0.01, double.MaxValue), DataType(DataType.Currency)] decimal Price
    );
}
