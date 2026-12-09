using Microsoft.EntityFrameworkCore;
using Order.Application.Interfaces;
using Order.Infrastructure.Data;
using SharedLibrary.logs;
using SharedLibrary.Responses;
using System.Linq.Expressions;
using DomainOrder = Order.Domain.Entities.Order;

namespace Order.Infrastructure.Repositories
{
    public class OrderRepository(OrderDbContext context) : IOrder
    {
        public async Task<Response> CreateAsync(DomainOrder entity)
        {
            try
            {
                entity.TotalPrice = entity.UnitPrice * entity.PurchaseQuantity;
                var added = context.Orders.Add(entity).Entity;
                await context.SaveChangesAsync();

                return added.Id > 0
                    ? new Response("Success", $"Order {added.Id} placed successfully")
                    : new Response("Error", "Error occurred while placing order");
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                return new Response("Error", "Error occurred placing new order");
            }
        }

        public async Task<Response> DeleteAsync(int id)
        {
            try
            {
                var existing = await context.Orders.FindAsync(id);
                if (existing is null)
                    return new Response("Error", $"Order {id} not found");

                context.Orders.Remove(existing);
                await context.SaveChangesAsync();
                return new Response("Success", $"Order {id} deleted successfully");
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                return new Response("Error", "Error occurred deleting order");
            }
        }

        public async Task<DomainOrder> FindByIdAsync(int id)
        {
            try
            {
                var order = await context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
                return order!;
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                throw;
            }
        }

        public async Task<IEnumerable<DomainOrder>> GetAllAsync()
        {
            try
            {
                return await context.Orders.AsNoTracking().ToListAsync();
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                throw;
            }
        }

        public async Task<DomainOrder> GetByAsync(Expression<Func<DomainOrder, bool>> expression)
        {
            try
            {
                var order = await context.Orders.AsNoTracking().Where(expression).FirstOrDefaultAsync();
                return order!;
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                throw;
            }
        }

        public async Task<IEnumerable<DomainOrder>> GetOrdersAsync(Expression<Func<DomainOrder, bool>> predicate)
        {
            try
            {
                return await context.Orders.AsNoTracking().Where(predicate).ToListAsync();
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                throw;
            }
        }

        public async Task<IEnumerable<DomainOrder>> GetOrdersByClientIdAsync(int clientId)
            => await GetOrdersAsync(o => o.ClientId == clientId);

        public async Task<Response> UpdateAsync(DomainOrder entity)
        {
            try
            {
                var existing = await context.Orders.FindAsync(entity.Id);
                if (existing is null)
                    return new Response("Error", $"Order {entity.Id} not found");

                existing.FoodItemId = entity.FoodItemId;
                existing.ClientId = entity.ClientId;
                existing.PurchaseQuantity = entity.PurchaseQuantity;
                existing.UnitPrice = entity.UnitPrice;
                existing.TotalPrice = entity.UnitPrice * entity.PurchaseQuantity;
                existing.Status = entity.Status;

                await context.SaveChangesAsync();
                return new Response("Success", $"Order {entity.Id} updated successfully");
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                return new Response("Error", "Error occurred updating order");
            }
        }
    }
}
