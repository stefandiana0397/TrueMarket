using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Notification.Application.Commands;

namespace TrueMarket.Notification.Infrastructure.Messaging.Consumers;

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
        _logger.LogInformation("Notification: sending confirmation email for order {OrderId}", evt.OrderId);

        // In a real system you'd fetch the buyer email from identity service or user profile.
        // Here we demonstrate the email dispatch.
        var command = new SendEmailCommand(
            To: $"buyer-{evt.BuyerId}@example.com",
            ToName: "Valued Customer",
            Subject: $"Your TrueMarketplace order #{evt.OrderId} is confirmed!",
            TemplateName: "order-confirmed",
            TemplateData: new Dictionary<string, string>
            {
                ["orderId"] = evt.OrderId.ToString(),
                ["customerName"] = "Valued Customer",
                ["totalAmount"] = "N/A",
                ["currency"] = "USD",
                ["estimatedDelivery"] = "5-7 business days"
            });

        await _mediator.Send(command, context.CancellationToken);
    }
}
