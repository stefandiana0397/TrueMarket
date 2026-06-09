using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Commands;

namespace TrueMarket.Order.Infrastructure.Messaging.Consumers;

public sealed class ShipmentCreatedConsumer : IConsumer<ShipmentCreatedEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<ShipmentCreatedConsumer> _logger;

    public ShipmentCreatedConsumer(IMediator mediator, ILogger<ShipmentCreatedConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ShipmentCreatedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation(
            "Received ShipmentCreatedEvent for order {OrderId}, shipment {ShipmentId}, tracking {TrackingNumber}",
            evt.OrderId, evt.ShipmentId, evt.TrackingNumber);

        var command = new MarkFulfillingCommand(evt.OrderId);
        var result = await _mediator.Send(command, context.CancellationToken);

        if (!result.IsSuccess)
        {
            _logger.LogError("Failed to mark order {OrderId} as fulfilling: {Error}", evt.OrderId, result.Error);
            throw new InvalidOperationException($"MarkFulfilling failed: {result.Error}");
        }
    }
}
