using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Commands;

namespace TrueMarket.Order.Infrastructure.Messaging.Consumers;

public sealed class PaymentSucceededConsumer : IConsumer<PaymentSucceededEvent>
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentSucceededConsumer> _logger;

    public PaymentSucceededConsumer(IMediator mediator, ILogger<PaymentSucceededConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentSucceededEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation(
            "Received PaymentSucceededEvent for order {OrderId}, PaymentIntentId={PaymentIntentId}",
            evt.OrderId, evt.PaymentIntentId);

        var command = new ConfirmOrderCommand(evt.OrderId, evt.PaymentIntentId);
        var result = await _mediator.Send(command, context.CancellationToken);

        if (result.IsSuccess)
        {
            _logger.LogInformation("Order {OrderId} confirmed after payment success", evt.OrderId);
        }
        else
        {
            _logger.LogError("Failed to confirm order {OrderId}: {Error}", evt.OrderId, result.Error);
            // Re-throwing causes MassTransit to retry with its configured retry policy
            throw new InvalidOperationException($"Order confirmation failed: {result.Error}");
        }
    }
}
