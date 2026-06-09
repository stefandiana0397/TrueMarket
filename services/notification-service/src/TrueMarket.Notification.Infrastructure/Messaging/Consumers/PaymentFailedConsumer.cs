using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Notification.Application.Commands;

namespace TrueMarket.Notification.Infrastructure.Messaging.Consumers;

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
        _logger.LogInformation("Notification: sending payment failure email for order {OrderId}", evt.OrderId);

        var command = new SendEmailCommand(
            To: $"buyer-{evt.BuyerId}@example.com",
            ToName: "Valued Customer",
            Subject: $"Payment failed for your TrueMarketplace order #{evt.OrderId}",
            TemplateName: "payment-failed",
            TemplateData: new Dictionary<string, string>
            {
                ["orderId"] = evt.OrderId.ToString(),
                ["customerName"] = "Valued Customer",
                ["failureReason"] = $"{evt.FailureCode}: {evt.FailureMessage}"
            });

        await _mediator.Send(command, context.CancellationToken);
    }
}
