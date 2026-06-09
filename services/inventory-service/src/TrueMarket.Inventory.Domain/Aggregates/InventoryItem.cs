namespace TrueMarket.Inventory.Domain.Aggregates;

public sealed class InventoryItem
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid ProductId { get; private init; }
    public Guid SellerId { get; private init; }
    public int QuantityOnHand { get; private set; }
    public int QuantityReserved { get; private set; }
    public int QuantityAvailable => QuantityOnHand - QuantityReserved;
    public int LowStockThreshold { get; private set; } = 5;
    public bool IsLowStock => QuantityAvailable <= LowStockThreshold;
    public bool IsDepletedAfterLastReservation { get; private set; }

    private InventoryItem() { }

    public static InventoryItem Create(Guid productId, Guid sellerId, int initialQuantity, int lowStockThreshold = 5)
    {
        if (initialQuantity < 0) throw new ArgumentException("Quantity cannot be negative.");
        return new InventoryItem
        {
            ProductId = productId,
            SellerId = sellerId,
            QuantityOnHand = initialQuantity,
            LowStockThreshold = lowStockThreshold
        };
    }

    public bool TryReserve(int quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.");
        if (QuantityAvailable < quantity) return false;

        QuantityReserved += quantity;
        IsDepletedAfterLastReservation = QuantityAvailable == 0;
        return true;
    }

    public void Release(int quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.");
        QuantityReserved = Math.Max(0, QuantityReserved - quantity);
        IsDepletedAfterLastReservation = false;
    }

    public void Commit(int quantity)
    {
        QuantityOnHand = Math.Max(0, QuantityOnHand - quantity);
        QuantityReserved = Math.Max(0, QuantityReserved - quantity);
    }

    public void Replenish(int quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.");
        QuantityOnHand += quantity;
        IsDepletedAfterLastReservation = false;
    }
}
