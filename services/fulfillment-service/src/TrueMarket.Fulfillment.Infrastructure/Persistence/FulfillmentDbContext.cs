using Microsoft.EntityFrameworkCore;
using TrueMarket.Fulfillment.Domain.Aggregates;

namespace TrueMarket.Fulfillment.Infrastructure.Persistence;

public sealed class FulfillmentDbContext : DbContext
{
    public FulfillmentDbContext(DbContextOptions<FulfillmentDbContext> options) : base(options) { }

    public DbSet<Shipment> Shipments => Set<Shipment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("fulfillment");

        modelBuilder.Entity<Shipment>(e =>
        {
            e.ToTable("shipments");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).ValueGeneratedNever();
            e.Property(s => s.OrderId).IsRequired();
            e.Property(s => s.CarrierName).HasMaxLength(100).IsRequired();
            e.Property(s => s.TrackingNumber).HasMaxLength(200).IsRequired();
            e.Property(s => s.TrackingUrl).HasMaxLength(500);
            e.Property(s => s.Status).IsRequired();
            e.Property(s => s.EstimatedDelivery).IsRequired();
            e.HasIndex(s => s.OrderId).IsUnique();
        });

        base.OnModelCreating(modelBuilder);
    }
}
