using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Interfaces;

namespace TrueMarket.Order.Application.Commands;

public sealed class ConfirmOrderCommandHandler : IRequestHandler<ConfirmOrderCommand, ConfirmOrderResult>
{
    private readonly IOrderRepository _repository;
    private readonly IEventPublisher _publisher;
    private readonly ILogger<ConfirmOrderCommandHandler> _logger;

    public ConfirmOrderCommandHandler(
        IOrderRepository repository,
        IEventPublisher publisher,
        ILogger<ConfirmOrderCommandHandler> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<ConfirmOrderResult> Handle(ConfirmOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await _repository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            _logger.LogWarning("Order {OrderId} not found for confirmation", command.OrderId);
            return new ConfirmOrderResult(false, $"Order {command.OrderId} not found.");
        }

        var result = order.Confirm(command.PaymentIntentId);
        if (result.IsFailure)
        {
            _logger.LogWarning("Failed to confirm order {OrderId}: {Error}", command.OrderId, result.Error);
            return new ConfirmOrderResult(false, result.Error);
        }

        await _repository.UpdateAsync(order, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var integrationEvent = new OrderConfirmedEvent(
            order.Id,
            order.BuyerId,
            command.PaymentIntentId,
            order.ConfirmedAt!.Value);

        await _publisher.PublishAsync(integrationEvent, "order.confirmed", cancellationToken);

        _logger.LogInformation("Order {OrderId} confirmed with payment {PaymentIntentId}",
            order.Id, command.PaymentIntentId);

        return new ConfirmOrderResult(true, null);
    }
}
