using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Payment.Application.Commands;

namespace TrueMarket.Payment.Infrastructure.Messaging.Consumers;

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
        _logger.LogInformation("Processing payment for order {OrderId}: {Amount} {Currency}",
            evt.OrderId, evt.TotalAmount, evt.Currency);

        var command = new ProcessPaymentCommand(
            OrderId: evt.OrderId,
            BuyerId: evt.BuyerId,
            Amount: evt.TotalAmount,
            Currency: evt.Currency,
            PaymentMethodId: "auto");

        var result = await _mediator.Send(command, context.CancellationToken);

        if (result.IsSuccess)
            _logger.LogInformation("Payment succeeded for order {OrderId}", evt.OrderId);
        else
            _logger.LogWarning("Payment failed for order {OrderId}: {Error}", evt.OrderId, result.Error);
    }
}
