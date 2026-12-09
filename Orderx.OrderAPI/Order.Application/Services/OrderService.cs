using Order.Application.DTOs;
using Order.Application.DTOs.Conversions;
using Order.Application.Interfaces;
using SharedLibrary.Responses;

namespace Order.Application.Services
{
    public class OrderService(IOrder orderRepo, IFoodItemClient foodItemClient) : IOrderService
    {
        public async Task<Response> PlaceOrderAsync(OrderDTO orderDto, CancellationToken cancellationToken = default)
        {
            var foodItem = await foodItemClient.GetFoodItemAsync(orderDto.FoodItemId, cancellationToken);
            if (foodItem is null)
                return new Response("Error", $"Food item {orderDto.FoodItemId} not found");

            if (orderDto.PurchaseQuantity > foodItem.Quantity)
                return new Response("Error", $"Insufficient stock for {foodItem.Name}. Available: {foodItem.Quantity}");

            var entity = OrderConversions.ToEntity(orderDto);
            entity.Id = 0;
            entity.UnitPrice = foodItem.Price;
            entity.TotalPrice = foodItem.Price * orderDto.PurchaseQuantity;
            entity.OrderedDate = DateTime.UtcNow;

            return await orderRepo.CreateAsync(entity);
        }

        public async Task<Response> UpdateOrderAsync(OrderDTO orderDto, CancellationToken cancellationToken = default)
        {
            var existing = await orderRepo.FindByIdAsync(orderDto.Id);
            if (existing is null)
                return new Response("Error", $"Order {orderDto.Id} not found");

            var foodItem = await foodItemClient.GetFoodItemAsync(orderDto.FoodItemId, cancellationToken);
            if (foodItem is null)
                return new Response("Error", $"Food item {orderDto.FoodItemId} not found");

            if (orderDto.PurchaseQuantity > foodItem.Quantity)
                return new Response("Error", $"Insufficient stock for {foodItem.Name}. Available: {foodItem.Quantity}");

            var updated = OrderConversions.ToEntity(orderDto);
            updated.UnitPrice = foodItem.Price;
            updated.TotalPrice = foodItem.Price * orderDto.PurchaseQuantity;
            updated.Status = existing.Status;

            return await orderRepo.UpdateAsync(updated);
        }

        public async Task<OrderDetailsDTO?> GetOrderDetailsAsync(int orderId, CancellationToken cancellationToken = default)
        {
            var order = await orderRepo.FindByIdAsync(orderId);
            if (order is null)
                return null;

            var foodItem = await foodItemClient.GetFoodItemAsync(order.FoodItemId, cancellationToken);
            var foodItemName = foodItem?.Name ?? "Unavailable";

            return new OrderDetailsDTO(
                order.Id,
                order.FoodItemId,
                order.ClientId,
                foodItemName,
                order.PurchaseQuantity,
                order.UnitPrice,
                order.TotalPrice,
                order.Status,
                order.OrderedDate);
        }

        public async Task<IEnumerable<OrderDTO>> GetOrdersByClientIdAsync(int clientId)
        {
            var orders = await orderRepo.GetOrdersByClientIdAsync(clientId);
            var (_, list) = OrderConversions.FromEntity(null, orders);
            return list ?? Enumerable.Empty<OrderDTO>();
        }
    }
}
