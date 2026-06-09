using Microsoft.EntityFrameworkCore;
using ReviewEntity = TrueMarket.Review.Domain.Aggregates.Review;

namespace TrueMarket.Review.Infrastructure.Persistence;

public sealed class ReviewDbContext : DbContext
{
    public ReviewDbContext(DbContextOptions<ReviewDbContext> options) : base(options) { }

    public DbSet<ReviewEntity> Reviews => Set<ReviewEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("reviews");

        modelBuilder.Entity<ReviewEntity>(e =>
        {
            e.ToTable("reviews");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).ValueGeneratedNever();
            e.Property(r => r.ProductId).IsRequired();
            e.Property(r => r.BuyerId).IsRequired();
            e.Property(r => r.OrderId).IsRequired();
            e.Property(r => r.Rating).IsRequired();
            e.Property(r => r.Title).HasMaxLength(200).IsRequired();
            e.Property(r => r.Body).HasMaxLength(5000);
            e.Property(r => r.IsVerifiedPurchase).IsRequired();

            // One review per buyer per product
            e.HasIndex([nameof(TrueMarket.Review.Domain.Aggregates.Review.ProductId), nameof(TrueMarket.Review.Domain.Aggregates.Review.BuyerId)]).IsUnique();
            e.HasIndex(r => r.ProductId);
            e.HasIndex(r => r.BuyerId);
        });

        base.OnModelCreating(modelBuilder);
    }
}
