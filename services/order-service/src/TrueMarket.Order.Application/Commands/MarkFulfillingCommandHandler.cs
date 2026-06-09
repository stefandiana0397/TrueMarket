using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Order.Application.Interfaces;

namespace TrueMarket.Order.Application.Commands;

public sealed class MarkFulfillingCommandHandler : IRequestHandler<MarkFulfillingCommand, MarkFulfillingResult>
{
    private readonly IOrderRepository _repository;
    private readonly ILogger<MarkFulfillingCommandHandler> _logger;

    public MarkFulfillingCommandHandler(IOrderRepository repository, ILogger<MarkFulfillingCommandHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<MarkFulfillingResult> Handle(MarkFulfillingCommand command, CancellationToken cancellationToken)
    {
        var order = await _repository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            _logger.LogWarning("Order {OrderId} not found when marking as fulfilling", command.OrderId);
            return new MarkFulfillingResult(false, $"Order {command.OrderId} not found.");
        }

        try
        {
            order.MarkFulfilling();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Cannot mark order {OrderId} as fulfilling: {Error}", command.OrderId, ex.Message);
            return new MarkFulfillingResult(false, ex.Message);
        }

        await _repository.UpdateAsync(order, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order {OrderId} marked as Fulfilling", command.OrderId);
        return new MarkFulfillingResult(true, null);
    }
}
