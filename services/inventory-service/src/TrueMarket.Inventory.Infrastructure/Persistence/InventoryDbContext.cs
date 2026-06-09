using Microsoft.EntityFrameworkCore;
using TrueMarket.Inventory.Domain.Aggregates;

namespace TrueMarket.Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inventory");
        modelBuilder.Entity<InventoryItem>(e =>
        {
            e.ToTable("inventory_items");
            e.HasKey(i => i.Id);
            e.Property(i => i.Id).ValueGeneratedNever();
            e.Property(i => i.ProductId).IsRequired();
            e.Property(i => i.SellerId).IsRequired();
            e.Property(i => i.QuantityOnHand).IsRequired();
            e.Property(i => i.QuantityReserved).IsRequired();
            e.Property(i => i.LowStockThreshold).IsRequired();
            e.Ignore(i => i.QuantityAvailable);
            e.Ignore(i => i.IsLowStock);
            e.HasIndex(i => i.ProductId).IsUnique();
            e.HasIndex(i => i.SellerId);
        });
        base.OnModelCreating(modelBuilder);
    }
}
