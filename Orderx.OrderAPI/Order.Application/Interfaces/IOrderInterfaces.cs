using Order.Application.DTOs;
using SharedLibrary.Interfaces;
using System.Linq.Expressions;
using DomainOrder = Order.Domain.Entities.Order;

namespace Order.Application.Interfaces
{
    public interface IOrder : IGenericInterface<DomainOrder>
    {
        Task<IEnumerable<DomainOrder>> GetOrdersAsync(Expression<Func<DomainOrder, bool>> predicate);
        Task<IEnumerable<DomainOrder>> GetOrdersByClientIdAsync(int clientId);
    }

    public interface IFoodItemClient
    {
        Task<FoodItemSummaryDTO?> GetFoodItemAsync(int foodItemId, CancellationToken cancellationToken = default);
    }

    public interface IOrderService
    {
        Task<SharedLibrary.Responses.Response> PlaceOrderAsync(OrderDTO orderDto, CancellationToken cancellationToken = default);
        Task<SharedLibrary.Responses.Response> UpdateOrderAsync(OrderDTO orderDto, CancellationToken cancellationToken = default);
        Task<OrderDetailsDTO?> GetOrderDetailsAsync(int orderId, CancellationToken cancellationToken = default);
        Task<IEnumerable<OrderDTO>> GetOrdersByClientIdAsync(int clientId);
    }
}
