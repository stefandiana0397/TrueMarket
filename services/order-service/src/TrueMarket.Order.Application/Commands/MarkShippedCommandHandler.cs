using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Order.Application.Interfaces;

namespace TrueMarket.Order.Application.Commands;

public sealed class MarkShippedCommandHandler : IRequestHandler<MarkShippedCommand, MarkShippedResult>
{
    private readonly IOrderRepository _repository;
    private readonly ILogger<MarkShippedCommandHandler> _logger;

    public MarkShippedCommandHandler(IOrderRepository repository, ILogger<MarkShippedCommandHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<MarkShippedResult> Handle(MarkShippedCommand command, CancellationToken cancellationToken)
    {
        var order = await _repository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            _logger.LogWarning("Order {OrderId} not found when marking as shipped", command.OrderId);
            return new MarkShippedResult(false, $"Order {command.OrderId} not found.");
        }

        try
        {
            order.MarkShipped();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Cannot mark order {OrderId} as shipped: {Error}", command.OrderId, ex.Message);
            return new MarkShippedResult(false, ex.Message);
        }

        await _repository.UpdateAsync(order, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order {OrderId} marked as Shipped", command.OrderId);
        return new MarkShippedResult(true, null);
    }
}
