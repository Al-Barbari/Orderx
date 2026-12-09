using Microsoft.EntityFrameworkCore;
using DomainFoodItem = FoodItem.Domain.Entities.FoodItem;

namespace FoodItem.Infrastructure.Data
{
    public class FoodItemDbContext(DbContextOptions<FoodItemDbContext> options) : DbContext(options)
    {
        public DbSet<DomainFoodItem> FoodItems { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<DomainFoodItem>(entity =>
            {
                entity.Property(f => f.Name)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.HasIndex(f => f.Name)
                    .IsUnique();

                entity.Property(f => f.Price)
                    .HasPrecision(18, 2);
            });
        }
    }
}
