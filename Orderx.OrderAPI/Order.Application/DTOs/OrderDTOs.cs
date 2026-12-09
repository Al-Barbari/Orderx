using System.ComponentModel.DataAnnotations;

namespace Order.Application.DTOs
{
    public record OrderDTO(
        int Id,
        [Range(1, int.MaxValue)] int FoodItemId,
        [Range(1, int.MaxValue)] int ClientId,
        [Range(1, int.MaxValue)] int PurchaseQuantity
    );

    public record OrderDetailsDTO(
        int OrderId,
        int FoodItemId,
        int ClientId,
        string FoodItemName,
        int PurchaseQuantity,
        decimal UnitPrice,
        decimal TotalPrice,
        string Status,
        DateTime OrderedDate
    );

    public record FoodItemSummaryDTO(
        int Id,
        string Name,
        int Quantity,
        decimal Price
    );
}
