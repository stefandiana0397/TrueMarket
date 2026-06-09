namespace TrueMarket.Contracts.Events;

public sealed record OrderPlacedEvent(
    Guid OrderId,
    Guid BuyerId,
    decimal TotalAmount,
    string Currency,
    IReadOnlyList<OrderItemSnapshot> Items,
    AddressSnapshot ShippingAddress,
    DateTime PlacedAt
);

public sealed record OrderConfirmedEvent(
    Guid OrderId,
    Guid BuyerId,
    string PaymentIntentId,
    DateTime ConfirmedAt
);

public sealed record OrderCancelledEvent(
    Guid OrderId,
    Guid BuyerId,
    string Reason,
    DateTime CancelledAt
);

public sealed record OrderItemSnapshot(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    string Currency
);

public sealed record AddressSnapshot(
    string Street,
    string City,
    string State,
    string PostalCode,
    string Country
);
