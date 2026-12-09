using Microsoft.EntityFrameworkCore;
using DomainOrder = Order.Domain.Entities.Order;

namespace Order.Infrastructure.Data
{
    public class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
    {
        public DbSet<DomainOrder> Orders { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<DomainOrder>(entity =>
            {
                entity.Property(o => o.UnitPrice).HasPrecision(18, 2);
                entity.Property(o => o.TotalPrice).HasPrecision(18, 2);
                entity.Property(o => o.Status).IsRequired().HasMaxLength(50);
            });
        }
    }
}
