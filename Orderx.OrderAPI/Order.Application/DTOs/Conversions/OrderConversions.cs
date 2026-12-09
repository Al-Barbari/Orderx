using DomainOrder = Order.Domain.Entities.Order;

namespace Order.Application.DTOs.Conversions
{
    public static class OrderConversions
    {
        public static DomainOrder ToEntity(OrderDTO dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            return new()
            {
                Id = dto.Id,
                FoodItemId = dto.FoodItemId,
                ClientId = dto.ClientId,
                PurchaseQuantity = dto.PurchaseQuantity
            };
        }

        public static (OrderDTO?, IEnumerable<OrderDTO>?) FromEntity(
            DomainOrder? order,
            IEnumerable<DomainOrder>? orders)
        {
            if (order is not null && orders is not null)
                throw new ArgumentException("Provide either a single entity or a collection, not both.");

            if (order is not null)
            {
                return (new OrderDTO(order.Id, order.FoodItemId, order.ClientId, order.PurchaseQuantity), null);
            }

            if (orders is not null)
            {
                return (null, orders.Select(o => new OrderDTO(o.Id, o.FoodItemId, o.ClientId, o.PurchaseQuantity)).ToList());
            }

            return (null, null);
        }
    }
}
