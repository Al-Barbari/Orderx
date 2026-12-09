using FoodItem.Application.Interfaces;
using FoodItem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using SharedLibrary.logs;
using SharedLibrary.Responses;
using System.Linq.Expressions;
using DomainFoodItem = FoodItem.Domain.Entities.FoodItem;

namespace FoodItem.Infrastructure.Repositories
{
    public class FoodItemRepository(FoodItemDbContext context) : IFoodItem
    {
        public async Task<Response> CreateAsync(DomainFoodItem entity)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(entity.Name))
                    return new Response("Error", "Food item name is required");

                var normalizedName = entity.Name.Trim().ToLower();
                var existing = await GetByAsync(f => f.Name != null && f.Name.ToLower() == normalizedName);
                if (existing is not null)
                    return new Response("Error", $"{entity.Name} already exists");

                entity.Name = entity.Name.Trim();
                var added = context.FoodItems.Add(entity).Entity;
                await context.SaveChangesAsync();

                return added.Id > 0
                    ? new Response("Success", $"{entity.Name} added to database successfully")
                    : new Response("Error", $"Error occurred while adding {entity.Name}");
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                return new Response("Error", "Error occurred adding new food item");
            }
        }

        public async Task<Response> DeleteAsync(int id)
        {
            try
            {
                var existing = await context.FoodItems.FindAsync(id);
                if (existing is null)
                    return new Response("Error", $"Food item with id {id} not found");

                context.FoodItems.Remove(existing);
                await context.SaveChangesAsync();
                return new Response("Success", $"{existing.Name} deleted successfully");
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                return new Response("Error", "Error occurred deleting food item");
            }
        }

        public async Task<DomainFoodItem> FindByIdAsync(int id)
        {
            try
            {
                var item = await context.FoodItems.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id);
                return item!;
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                throw;
            }
        }

        public async Task<IEnumerable<DomainFoodItem>> GetAllAsync()
        {
            try
            {
                return await context.FoodItems.AsNoTracking().ToListAsync();
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                throw;
            }
        }

        public async Task<DomainFoodItem> GetByAsync(Expression<Func<DomainFoodItem, bool>> expression)
        {
            try
            {
                var item = await context.FoodItems.AsNoTracking().Where(expression).FirstOrDefaultAsync();
                return item!;
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                throw;
            }
        }

        public async Task<Response> UpdateAsync(DomainFoodItem entity)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(entity.Name))
                    return new Response("Error", "Food item name is required");

                var existing = await context.FoodItems.FindAsync(entity.Id);
                if (existing is null)
                    return new Response("Error", $"Food item with id {entity.Id} not found");

                var normalizedName = entity.Name.Trim().ToLower();
                var duplicate = await GetByAsync(f => f.Id != entity.Id && f.Name != null && f.Name.ToLower() == normalizedName);
                if (duplicate is not null)
                    return new Response("Error", $"{entity.Name} already exists");

                existing.Name = entity.Name.Trim();
                existing.Price = entity.Price;
                existing.Quantity = entity.Quantity;

                await context.SaveChangesAsync();
                return new Response("Success", $"{existing.Name} updated successfully");
            }
            catch (Exception ex)
            {
                LogExcepion.LogExceptions(ex);
                return new Response("Error", "Error occurred updating food item");
            }
        }
    }
}
