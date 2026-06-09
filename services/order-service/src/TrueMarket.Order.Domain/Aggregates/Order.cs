using TrueMarket.Order.Domain.Common;
using TrueMarket.Order.Domain.Enums;
using TrueMarket.Order.Domain.ValueObjects;

namespace TrueMarket.Order.Domain.Aggregates;

public sealed class Order : AggregateRoot
{
    public Guid BuyerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public Money TotalAmount { get; private set; } = Money.Zero();
    public Address ShippingAddress { get; private set; } = null!;
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    private readonly List<OrderItem> _items = [];
    public DateTime PlacedAt { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public string? PaymentIntentId { get; private set; }

    // EF Core needs a parameterless constructor
    private Order() { }

    /// <summary>
    /// Factory method: creates and places a new order. Raises OrderPlacedDomainEvent.
    /// </summary>
    public static Result<Order> Place(
        Guid buyerId,
        IReadOnlyList<OrderItemRequest> items,
        Address shippingAddress)
    {
        if (buyerId == Guid.Empty)
            return Result<Order>.Failure("BuyerId cannot be empty.");
        if (items is null || items.Count == 0)
            return Result<Order>.Failure("Order must contain at least one item.");

        var order = new Order
        {
            BuyerId = buyerId,
            Status = OrderStatus.Pending,
            ShippingAddress = shippingAddress,
            PlacedAt = DateTime.UtcNow
        };

        foreach (var req in items)
        {
            var item = OrderItem.Create(order.Id, req.ProductId, req.ProductName, req.Quantity,
                new Money(req.UnitPrice, req.Currency));
            order._items.Add(item);
        }

        order.TotalAmount = order._items
            .Aggregate(Money.Zero(items[0].Currency), (acc, i) => acc.Add(i.LineTotal));

        order.Version = 1;
        order.RaiseDomainEvent(new OrderPlacedDomainEvent(
            order.Id, order.BuyerId, order.TotalAmount, order.ShippingAddress, order._items.AsReadOnly()));

        return Result<Order>.Success(order);
    }

    /// <summary>
    /// Transitions the order to Confirmed after payment succeeds.
    /// </summary>
    public Result Confirm(string paymentIntentId)
    {
        if (Status is not OrderStatus.Pending and not OrderStatus.AwaitingPayment)
            return Result.Failure($"Cannot confirm order in status '{Status}'.");
        if (string.IsNullOrWhiteSpace(paymentIntentId))
            return Result.Failure("Payment intent ID is required to confirm the order.");

        Status = OrderStatus.Confirmed;
        PaymentIntentId = paymentIntentId;
        ConfirmedAt = DateTime.UtcNow;
        Version++;

        RaiseDomainEvent(new OrderConfirmedDomainEvent(Id, BuyerId, paymentIntentId, ConfirmedAt.Value));

        return Result.Success();
    }

    /// <summary>
    /// Cancels the order if it is in a cancellable state.
    /// </summary>
    public Result Cancel(string reason)
    {
        if (Status is OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Refunded)
            return Result.Failure($"Cannot cancel order in status '{Status}'.");
        if (string.IsNullOrWhiteSpace(reason))
            return Result.Failure("A cancellation reason must be provided.");

        Status = OrderStatus.Cancelled;
        CancellationReason = reason;
        CancelledAt = DateTime.UtcNow;
        Version++;

        RaiseDomainEvent(new OrderCancelledDomainEvent(Id, BuyerId, reason, CancelledAt.Value));

        return Result.Success();
    }

    public void MarkFulfilling()
    {
        if (Status == OrderStatus.Fulfilling) return;
        if (Status != OrderStatus.Confirmed)
            throw new InvalidOperationException($"Cannot mark as fulfilling when status is '{Status}'.");
        Status = OrderStatus.Fulfilling;
        Version++;
    }

    public void MarkShipped()
    {
        if (Status == OrderStatus.Shipped || Status == OrderStatus.Delivered) return;
        if (Status != OrderStatus.Fulfilling)
            throw new InvalidOperationException($"Cannot mark as shipped when status is '{Status}'.");
        Status = OrderStatus.Shipped;
        Version++;
    }

    public void MarkDelivered()
    {
        if (Status == OrderStatus.Delivered) return;
        if (Status != OrderStatus.Shipped && Status != OrderStatus.Fulfilling)
            throw new InvalidOperationException($"Cannot mark as delivered when status is '{Status}'.");
        Status = OrderStatus.Delivered;
        Version++;
    }
}

// ── Domain Events ─────────────────────────────────────────────────────────────

public sealed record OrderPlacedDomainEvent(
    Guid OrderId,
    Guid BuyerId,
    Money TotalAmount,
    Address ShippingAddress,
    IReadOnlyList<OrderItem> Items
);

public sealed record OrderConfirmedDomainEvent(
    Guid OrderId,
    Guid BuyerId,
    string PaymentIntentId,
    DateTime ConfirmedAt
);

public sealed record OrderCancelledDomainEvent(
    Guid OrderId,
    Guid BuyerId,
    string Reason,
    DateTime CancelledAt
);

// ── Value Object helper ───────────────────────────────────────────────────────

public sealed record OrderItemRequest(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    string Currency
);
