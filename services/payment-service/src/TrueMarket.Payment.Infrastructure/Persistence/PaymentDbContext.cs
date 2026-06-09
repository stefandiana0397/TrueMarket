using Microsoft.EntityFrameworkCore;

namespace TrueMarket.Payment.Infrastructure.Persistence;

public sealed class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }

    public DbSet<Domain.Aggregates.Payment> Payments => Set<Domain.Aggregates.Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("payments");
        modelBuilder.Entity<Domain.Aggregates.Payment>(e =>
        {
            e.ToTable("payments");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).ValueGeneratedNever();
            e.Property(p => p.OrderId).IsRequired();
            e.Property(p => p.BuyerId).IsRequired();
            e.Property(p => p.Amount).HasPrecision(18, 4).IsRequired();
            e.Property(p => p.Currency).HasMaxLength(3).IsRequired();
            e.Property(p => p.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(p => p.PaymentIntentId).HasMaxLength(100);
            e.Property(p => p.FailureCode).HasMaxLength(50);
            e.Property(p => p.FailureMessage).HasMaxLength(500);
            e.Property(p => p.RefundId).HasMaxLength(100);
            e.HasIndex(p => p.OrderId);
            e.HasIndex(p => p.BuyerId);
        });
        base.OnModelCreating(modelBuilder);
    }
}
