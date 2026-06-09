using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Inventory.Application.Commands;

namespace TrueMarket.Inventory.Infrastructure.Messaging.Consumers;

public sealed class PaymentFailedConsumer : IConsumer<PaymentFailedEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentFailedConsumer> _logger;

    public PaymentFailedConsumer(IMediator mediator, ILogger<PaymentFailedConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentFailedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("Inventory: releasing stock for failed payment on order {OrderId}", evt.OrderId);

        var command = new ReleaseStockCommand(evt.OrderId, $"Payment failed: {evt.FailureCode}");
        await _mediator.Send(command, context.CancellationToken);
    }
}
