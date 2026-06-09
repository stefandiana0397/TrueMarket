using MediatR;

namespace TrueMarket.Inventory.Application.Commands;

public sealed record ReserveStockCommand(
    Guid OrderId,
    IReadOnlyList<StockReservationItem> Items
) : IRequest<ReserveStockResult>;

public sealed record StockReservationItem(Guid ProductId, int Quantity);

public sealed record ReserveStockResult(bool IsSuccess, Guid? ReservationId, string? Error);

public sealed record ReleaseStockCommand(
    Guid OrderId,
    string Reason
) : IRequest<bool>;
