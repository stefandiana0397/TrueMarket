using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;

namespace TrueMarket.Inventory.Application.Commands;

public interface IInventoryRepository
{
    Task<Domain.Aggregates.InventoryItem?> GetByProductIdAsync(Guid productId, CancellationToken ct = default);
    Task UpdateAsync(Domain.Aggregates.InventoryItem item, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IInventoryLock
{
    Task<bool> TryAtomicReserveAsync(Guid productId, int quantity, CancellationToken ct = default);
    Task ReleaseAsync(Guid productId, int quantity, CancellationToken ct = default);
}

public interface IInventoryEventPublisher
{
    Task PublishAsync<T>(T evt, string topic, CancellationToken ct = default) where T : class;
}

public sealed class ReserveStockCommandHandler : IRequestHandler<ReserveStockCommand, ReserveStockResult>
{
    private readonly IInventoryLock _lock;
    private readonly IInventoryRepository _repository;
    private readonly IInventoryEventPublisher _publisher;
    private readonly ILogger<ReserveStockCommandHandler> _logger;

    public ReserveStockCommandHandler(
        IInventoryLock inventoryLock,
        IInventoryRepository repository,
        IInventoryEventPublisher publisher,
        ILogger<ReserveStockCommandHandler> logger)
    {
        _lock = inventoryLock;
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<ReserveStockResult> Handle(ReserveStockCommand command, CancellationToken ct)
    {
        var reservationId = Guid.NewGuid();
        var reservedItems = new List<ReservedItemSnapshot>();

        foreach (var item in command.Items)
        {
            // Atomic check-and-decrement via Redis Lua script
            var locked = await _lock.TryAtomicReserveAsync(item.ProductId, item.Quantity, ct);
            if (!locked)
            {
                // Roll back already reserved items
                foreach (var reserved in reservedItems)
                    await _lock.ReleaseAsync(reserved.ProductId, reserved.Quantity, ct);

                _logger.LogWarning("Insufficient stock for product {ProductId} (qty={Qty})",
                    item.ProductId, item.Quantity);
                return new ReserveStockResult(false, null, $"Insufficient stock for product {item.ProductId}.");
            }
            reservedItems.Add(new ReservedItemSnapshot(item.ProductId, item.Quantity));
        }

        var integrationEvent = new InventoryReservedEvent(
            reservationId, command.OrderId, reservedItems, DateTime.UtcNow);
        await _publisher.PublishAsync(integrationEvent, "inventory.reserved", ct);

        _logger.LogInformation("Inventory reserved for order {OrderId}, reservation {ReservationId}",
            command.OrderId, reservationId);

        return new ReserveStockResult(true, reservationId, null);
    }
}
