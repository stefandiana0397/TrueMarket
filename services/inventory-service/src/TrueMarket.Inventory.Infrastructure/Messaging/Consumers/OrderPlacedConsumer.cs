using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Inventory.Application.Commands;

namespace TrueMarket.Inventory.Infrastructure.Messaging.Consumers;

public sealed class OrderPlacedConsumer : IConsumer<OrderPlacedEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<OrderPlacedConsumer> _logger;

    public OrderPlacedConsumer(IMediator mediator, ILogger<OrderPlacedConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderPlacedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("Inventory: processing OrderPlaced for order {OrderId}", evt.OrderId);

        var items = evt.Items
            .Select(i => new StockReservationItem(i.ProductId, i.Quantity))
            .ToList()
            .AsReadOnly();

        var command = new ReserveStockCommand(evt.OrderId, items);
        var result = await _mediator.Send(command, context.CancellationToken);

        if (!result.IsSuccess)
        {
            _logger.LogError("Stock reservation failed for order {OrderId}: {Error}", evt.OrderId, result.Error);
            // Throwing causes MassTransit to retry, and eventually move to dead letter
            throw new InvalidOperationException($"Stock reservation failed: {result.Error}");
        }
    }
}
