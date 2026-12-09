using Microsoft.EntityFrameworkCore;
using DomainFoodItem = FoodItem.Domain.Entities.FoodItem;

namespace FoodItem.Infrastructure.Data
{
    public class FoodItemDbContext(DbContextOptions<FoodItemDbContext> options) : DbContext(options)
    {
        public DbSet<DomainFoodItem> FoodItems { get; set; } = null!;
    }
}
