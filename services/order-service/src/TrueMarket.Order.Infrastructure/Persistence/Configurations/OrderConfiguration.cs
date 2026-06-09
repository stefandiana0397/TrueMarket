using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TrueMarket.Order.Domain.Aggregates;
using TrueMarket.Order.Domain.Enums;
using TrueMarket.Order.Domain.ValueObjects;

namespace TrueMarket.Order.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Domain.Aggregates.Order>
{
    public void Configure(EntityTypeBuilder<Domain.Aggregates.Order> builder)
    {
        builder.ToTable("orders");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.BuyerId).IsRequired();
        builder.Property(o => o.Version).IsConcurrencyToken();

        builder.Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.OwnsOne(o => o.TotalAmount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("total_amount").HasPrecision(18, 4).IsRequired();
            money.Property(m => m.Currency).HasColumnName("total_currency").HasMaxLength(3).IsRequired();
        });

        builder.OwnsOne(o => o.ShippingAddress, addr =>
        {
            addr.Property(a => a.Street).HasColumnName("shipping_street").HasMaxLength(200).IsRequired();
            addr.Property(a => a.City).HasColumnName("shipping_city").HasMaxLength(100).IsRequired();
            addr.Property(a => a.State).HasColumnName("shipping_state").HasMaxLength(100);
            addr.Property(a => a.PostalCode).HasColumnName("shipping_postal_code").HasMaxLength(20).IsRequired();
            addr.Property(a => a.Country).HasColumnName("shipping_country").HasMaxLength(2).IsRequired();
        });

        builder.Property(o => o.PlacedAt).IsRequired();
        builder.Property(o => o.ConfirmedAt);
        builder.Property(o => o.CancelledAt);
        builder.Property(o => o.CancellationReason).HasMaxLength(500);
        builder.Property(o => o.PaymentIntentId).HasMaxLength(100);

        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(o => o.BuyerId);
        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.PlacedAt);
    }
}

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.OrderId).IsRequired();
        builder.Property(i => i.ProductId).IsRequired();
        builder.Property(i => i.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(i => i.Quantity).IsRequired();

        builder.OwnsOne(i => i.UnitPrice, money =>
        {
            money.Property(m => m.Amount).HasColumnName("unit_price").HasPrecision(18, 4).IsRequired();
            money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        });

        builder.Ignore(i => i.LineTotal);

        builder.HasIndex(i => i.OrderId);
        builder.HasIndex(i => i.ProductId);
    }
}
