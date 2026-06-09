using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Commands;

namespace TrueMarket.Order.Infrastructure.Messaging.Consumers;

public sealed class ShipmentShippedConsumer : IConsumer<ShipmentShippedEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<ShipmentShippedConsumer> _logger;

    public ShipmentShippedConsumer(IMediator mediator, ILogger<ShipmentShippedConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ShipmentShippedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation(
            "Received ShipmentShippedEvent for order {OrderId}, tracking {TrackingNumber}",
            evt.OrderId, evt.TrackingNumber);

        var result = await _mediator.Send(new MarkShippedCommand(evt.OrderId), context.CancellationToken);

        if (!result.IsSuccess)
        {
            _logger.LogError("Failed to mark order {OrderId} as shipped: {Error}", evt.OrderId, result.Error);
            throw new InvalidOperationException($"MarkShipped failed: {result.Error}");
        }
    }
}
