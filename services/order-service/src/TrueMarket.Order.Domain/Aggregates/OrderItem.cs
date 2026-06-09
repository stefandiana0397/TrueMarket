using TrueMarket.Order.Domain.ValueObjects;

namespace TrueMarket.Order.Domain.Aggregates;

public sealed class OrderItem
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private init; }
    public string ProductName { get; private init; } = string.Empty;
    public int Quantity { get; private init; }
    public Money UnitPrice { get; private init; } = Money.Zero();

    public Money LineTotal => UnitPrice.Multiply(Quantity);

    // EF Core constructor
    private OrderItem() { }

    public static OrderItem Create(Guid orderId, Guid productId, string productName, int quantity, Money unitPrice)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (!unitPrice.IsPositive) throw new ArgumentException("Unit price must be positive.", nameof(unitPrice));
        if (string.IsNullOrWhiteSpace(productName)) throw new ArgumentException("Product name cannot be empty.", nameof(productName));

        return new OrderItem
        {
            OrderId = orderId,
            ProductId = productId,
            ProductName = productName.Trim(),
            Quantity = quantity,
            UnitPrice = unitPrice
        };
    }
}
