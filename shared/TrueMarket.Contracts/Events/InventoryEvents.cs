namespace TrueMarket.Contracts.Events;

public sealed record InventoryReservedEvent(
    Guid ReservationId,
    Guid OrderId,
    IReadOnlyList<ReservedItemSnapshot> Items,
    DateTime ReservedAt
);

public sealed record InventoryReleasedEvent(
    Guid ReservationId,
    Guid OrderId,
    string Reason,
    DateTime ReleasedAt
);

public sealed record StockDepletedEvent(
    Guid ProductId,
    string ProductName,
    Guid SellerId,
    DateTime DepletedAt
);

public sealed record ReservedItemSnapshot(
    Guid ProductId,
    int Quantity
);
