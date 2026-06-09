using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Commands;

namespace TrueMarket.Order.Infrastructure.Messaging.Consumers;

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
        _logger.LogWarning(
            "Received PaymentFailedEvent for order {OrderId}: {FailureCode} - {FailureMessage}",
            evt.OrderId, evt.FailureCode, evt.FailureMessage);

        var reason = $"Payment failed: {evt.FailureCode} - {evt.FailureMessage}";
        var command = new CancelOrderCommand(evt.OrderId, evt.BuyerId, reason);
        var result = await _mediator.Send(command, context.CancellationToken);

        if (result.IsSuccess)
        {
            _logger.LogInformation("Order {OrderId} cancelled after payment failure", evt.OrderId);
        }
        else
        {
            _logger.LogError("Failed to cancel order {OrderId}: {Error}", evt.OrderId, result.Error);
        }
    }
}
