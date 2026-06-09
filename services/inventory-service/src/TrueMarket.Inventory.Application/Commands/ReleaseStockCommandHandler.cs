using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;

namespace TrueMarket.Inventory.Application.Commands;

public sealed class ReleaseStockCommandHandler : IRequestHandler<ReleaseStockCommand, bool>
{
    private readonly IInventoryRepository _repository;
    private readonly IInventoryLock _lock;
    private readonly IInventoryEventPublisher _publisher;
    private readonly ILogger<ReleaseStockCommandHandler> _logger;

    public ReleaseStockCommandHandler(
        IInventoryRepository repository,
        IInventoryLock inventoryLock,
        IInventoryEventPublisher publisher,
        ILogger<ReleaseStockCommandHandler> logger)
    {
        _repository = repository;
        _lock = inventoryLock;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<bool> Handle(ReleaseStockCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Releasing stock for order {OrderId}. Reason: {Reason}",
            command.OrderId, command.Reason);

        // In production you'd look up a Reservation table to know which items to release.
        // Here we emit the event and let downstream services reconcile.
        var evt = new InventoryReleasedEvent(
            Guid.NewGuid(), command.OrderId, command.Reason, DateTime.UtcNow);

        await _publisher.PublishAsync(evt, "inventory.released", ct);

        return true;
    }
}
