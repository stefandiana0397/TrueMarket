namespace TrueMarket.Contracts.Events;

public sealed record ShipmentShippedEvent(
    Guid ShipmentId,
    Guid OrderId,
    string CarrierName,
    string TrackingNumber,
    string TrackingUrl,
    DateTime ShippedAt
);

public sealed record ShipmentCreatedEvent(
    Guid ShipmentId,
    Guid OrderId,
    string CarrierName,
    string TrackingNumber,
    string TrackingUrl,
    DateTime EstimatedDelivery,
    DateTime CreatedAt
);

public sealed record ShipmentDeliveredEvent(
    Guid ShipmentId,
    Guid OrderId,
    DateTime DeliveredAt,
    string SignedBy
);
