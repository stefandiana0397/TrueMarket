using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Commands;

namespace TrueMarket.Order.Infrastructure.Messaging.Consumers;

public sealed class ShipmentDeliveredConsumer : IConsumer<ShipmentDeliveredEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<ShipmentDeliveredConsumer> _logger;

    public ShipmentDeliveredConsumer(IMediator mediator, ILogger<ShipmentDeliveredConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ShipmentDeliveredEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("Received ShipmentDeliveredEvent for order {OrderId}", evt.OrderId);

        var result = await _mediator.Send(new MarkDeliveredCommand(evt.OrderId), context.CancellationToken);

        if (!result.IsSuccess)
        {
            _logger.LogError("Failed to mark order {OrderId} as delivered: {Error}", evt.OrderId, result.Error);
            throw new InvalidOperationException($"MarkDelivered failed: {result.Error}");
        }
    }
}
