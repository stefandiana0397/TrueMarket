using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Fulfillment.Application.Commands;

namespace TrueMarket.Fulfillment.Infrastructure.Messaging.Consumers;

public sealed class OrderConfirmedConsumer : IConsumer<OrderConfirmedEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<OrderConfirmedConsumer> _logger;

    public OrderConfirmedConsumer(IMediator mediator, ILogger<OrderConfirmedConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderConfirmedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("Fulfillment: creating shipment for confirmed order {OrderId}", evt.OrderId);

        // In a real system the confirmed event would include the shipping address.
        // Here we use a placeholder address; in production this would be fetched from the Order service.
        var destination = new AddressInfo("123 Main St", "Springfield", "IL", "62701", "US");
        var command = new CreateShipmentCommand(evt.OrderId, destination);
        var result = await _mediator.Send(command, context.CancellationToken);

        if (!result.IsSuccess)
        {
            _logger.LogError("Failed to create shipment for order {OrderId}: {Error}", evt.OrderId, result.Error);
            throw new InvalidOperationException($"Shipment creation failed: {result.Error}");
        }
    }
}
