using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Order.Application.Interfaces;

namespace TrueMarket.Order.Application.Commands;

public sealed class MarkDeliveredCommandHandler : IRequestHandler<MarkDeliveredCommand, MarkDeliveredResult>
{
    private readonly IOrderRepository _repository;
    private readonly ILogger<MarkDeliveredCommandHandler> _logger;

    public MarkDeliveredCommandHandler(IOrderRepository repository, ILogger<MarkDeliveredCommandHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<MarkDeliveredResult> Handle(MarkDeliveredCommand command, CancellationToken cancellationToken)
    {
        var order = await _repository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            _logger.LogWarning("Order {OrderId} not found when marking as delivered", command.OrderId);
            return new MarkDeliveredResult(false, $"Order {command.OrderId} not found.");
        }

        try
        {
            order.MarkDelivered();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Cannot mark order {OrderId} as delivered: {Error}", command.OrderId, ex.Message);
            return new MarkDeliveredResult(false, ex.Message);
        }

        await _repository.UpdateAsync(order, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order {OrderId} marked as Delivered", command.OrderId);
        return new MarkDeliveredResult(true, null);
    }
}
