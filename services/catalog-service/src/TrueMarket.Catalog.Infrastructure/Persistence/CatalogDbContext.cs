using Microsoft.EntityFrameworkCore;
using TrueMarket.Catalog.Domain.Aggregates;

namespace TrueMarket.Catalog.Infrastructure.Persistence;

public sealed class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("catalog");

        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("products");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).ValueGeneratedNever();
            e.Property(p => p.SellerId).IsRequired();
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.Description).HasMaxLength(4000);
            e.Property(p => p.Category).HasMaxLength(100).IsRequired();
            e.Property(p => p.ImageUrl).HasMaxLength(500);
            e.Property(p => p.IsActive).IsRequired().HasDefaultValue(true);

            e.OwnsOne(p => p.Price, price =>
            {
                price.Property(pr => pr.Amount).HasColumnName("price").HasPrecision(18, 4).IsRequired();
                price.Property(pr => pr.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
            });

            // Store tags as JSON array in postgres
            e.Property<List<string>>("_tags")
                .HasColumnName("tags")
                .HasColumnType("jsonb")
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            e.HasIndex(p => p.SellerId);
            e.HasIndex(p => p.Category);
            e.HasIndex(p => p.IsActive);
        });

        base.OnModelCreating(modelBuilder);
    }
}
