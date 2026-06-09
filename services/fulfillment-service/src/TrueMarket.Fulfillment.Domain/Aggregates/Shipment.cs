namespace TrueMarket.Fulfillment.Domain.Aggregates;

public sealed class Shipment
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrderId { get; private init; }
    public string CarrierName { get; private set; } = string.Empty;
    public string TrackingNumber { get; private set; } = string.Empty;
    public string TrackingUrl { get; private set; } = string.Empty;
    public ShipmentStatus Status { get; private set; }
    public DateTime EstimatedDelivery { get; private set; }
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;
    public DateTime? DeliveredAt { get; private set; }
    public string? SignedBy { get; private set; }

    private Shipment() { }

    public static Shipment Create(
        Guid orderId, string carrier, string trackingNumber,
        string trackingUrl, DateTime estimatedDelivery)
    {
        if (orderId == Guid.Empty) throw new ArgumentException("OrderId required.");
        if (string.IsNullOrWhiteSpace(trackingNumber)) throw new ArgumentException("TrackingNumber required.");

        return new Shipment
        {
            OrderId = orderId,
            CarrierName = carrier,
            TrackingNumber = trackingNumber,
            TrackingUrl = trackingUrl,
            Status = ShipmentStatus.Created,
            EstimatedDelivery = estimatedDelivery
        };
    }

    public void MarkShipped()
    {
        Status = ShipmentStatus.Shipped;
    }

    public void MarkDelivered(string signedBy)
    {
        Status = ShipmentStatus.Delivered;
        DeliveredAt = DateTime.UtcNow;
        SignedBy = signedBy;
    }
}

public enum ShipmentStatus
{
    Created = 0,
    Shipped = 1,
    InTransit = 2,
    OutForDelivery = 3,
    Delivered = 4,
    Failed = 5,
    Returned = 6
}
