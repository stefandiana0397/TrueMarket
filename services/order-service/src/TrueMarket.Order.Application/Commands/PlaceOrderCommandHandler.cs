using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Order.Application.Interfaces;
using TrueMarket.Order.Domain.Aggregates;
using TrueMarket.Order.Domain.ValueObjects;
using OrderEntity = TrueMarket.Order.Domain.Aggregates.Order;

namespace TrueMarket.Order.Application.Commands;

public sealed class PlaceOrderCommandHandler : IRequestHandler<PlaceOrderCommand, PlaceOrderResult>
{
    private readonly IOrderRepository _repository;
    private readonly IEventPublisher _publisher;
    private readonly ILogger<PlaceOrderCommandHandler> _logger;

    public PlaceOrderCommandHandler(
        IOrderRepository repository,
        IEventPublisher publisher,
        ILogger<PlaceOrderCommandHandler> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<PlaceOrderResult> Handle(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Placing order for buyer {BuyerId} with {ItemCount} items",
            command.BuyerId, command.Items.Count);

        var address = Address.Create(
            command.ShippingAddress.Street,
            command.ShippingAddress.City,
            command.ShippingAddress.State,
            command.ShippingAddress.PostalCode,
            command.ShippingAddress.Country);

        var itemRequests = command.Items
            .Select(i => new OrderItemRequest(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Currency))
            .ToList()
            .AsReadOnly();

        var result = OrderEntity.Place(command.BuyerId, itemRequests, address);

        if (result.IsFailure)
        {
            _logger.LogWarning("Failed to place order for buyer {BuyerId}: {Error}", command.BuyerId, result.Error);
            return new PlaceOrderResult(false, null, result.Error);
        }

        var order = result.Value!;
        await _repository.AddAsync(order, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        // Publish integration event to Kafka
        var integrationEvent = new OrderPlacedEvent(
            order.Id,
            order.BuyerId,
            order.TotalAmount.Amount,
            order.TotalAmount.Currency,
            order.Items.Select(i => new OrderItemSnapshot(
                i.ProductId, i.ProductName, i.Quantity, i.UnitPrice.Amount, i.UnitPrice.Currency)).ToList(),
            new AddressSnapshot(
                order.ShippingAddress.Street,
                order.ShippingAddress.City,
                order.ShippingAddress.State,
                order.ShippingAddress.PostalCode,
                order.ShippingAddress.Country),
            order.PlacedAt);

        await _publisher.PublishAsync(integrationEvent, KafkaTopics.OrderPlaced, cancellationToken);

        _logger.LogInformation("Order {OrderId} placed successfully for buyer {BuyerId}", order.Id, order.BuyerId);

        return new PlaceOrderResult(true, order.Id, null);
    }
}

internal static class KafkaTopics
{
    public const string OrderPlaced = "order.placed";
    public const string OrderConfirmed = "order.confirmed";
    public const string OrderCancelled = "order.cancelled";
}
