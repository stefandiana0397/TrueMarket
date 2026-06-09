using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Interfaces;

namespace TrueMarket.Order.Application.Commands;

public sealed class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, CancelOrderResult>
{
    private readonly IOrderRepository _repository;
    private readonly IEventPublisher _publisher;
    private readonly ILogger<CancelOrderCommandHandler> _logger;

    public CancelOrderCommandHandler(
        IOrderRepository repository,
        IEventPublisher publisher,
        ILogger<CancelOrderCommandHandler> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<CancelOrderResult> Handle(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await _repository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            return new CancelOrderResult(false, $"Order {command.OrderId} not found.");
        }

        // Only the buyer or an admin (system) may cancel
        if (order.BuyerId != command.RequestedByUserId)
        {
            return new CancelOrderResult(false, "You are not authorised to cancel this order.");
        }

        var result = order.Cancel(command.Reason);
        if (result.IsFailure)
        {
            _logger.LogWarning("Failed to cancel order {OrderId}: {Error}", command.OrderId, result.Error);
            return new CancelOrderResult(false, result.Error);
        }

        await _repository.UpdateAsync(order, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var integrationEvent = new OrderCancelledEvent(
            order.Id,
            order.BuyerId,
            command.Reason,
            order.CancelledAt!.Value);

        await _publisher.PublishAsync(integrationEvent, "order.cancelled", cancellationToken);

        _logger.LogInformation("Order {OrderId} cancelled by user {UserId}. Reason: {Reason}",
            order.Id, command.RequestedByUserId, command.Reason);

        return new CancelOrderResult(true, null);
    }
}
