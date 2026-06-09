using MediatR;
using TrueMarket.Order.Application.DTOs;
using TrueMarket.Order.Application.Interfaces;
using TrueMarket.Order.Domain.Aggregates;

namespace TrueMarket.Order.Application.Queries;

public sealed class GetOrderQueryHandler : IRequestHandler<GetOrderQuery, OrderDto?>
{
    private readonly IOrderRepository _repository;

    public GetOrderQueryHandler(IOrderRepository repository) => _repository = repository;

    public async Task<OrderDto?> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await _repository.GetByIdAsync(request.OrderId, cancellationToken);

        if (order is null) return null;

        // Buyers can only see their own orders
        if (order.BuyerId != request.RequestedByUserId) return null;

        return MapToDto(order);
    }

    internal static OrderDto MapToDto(Domain.Aggregates.Order order) =>
        new(
            order.Id,
            order.BuyerId,
            order.Status,
            order.TotalAmount.Amount,
            order.TotalAmount.Currency,
            new AddressDto(
                order.ShippingAddress.Street,
                order.ShippingAddress.City,
                order.ShippingAddress.State,
                order.ShippingAddress.PostalCode,
                order.ShippingAddress.Country),
            order.Items.Select(i => new OrderItemDto(
                i.Id, i.ProductId, i.ProductName, i.Quantity,
                i.UnitPrice.Amount, i.LineTotal.Amount, i.UnitPrice.Currency)).ToList(),
            order.PlacedAt,
            order.ConfirmedAt,
            order.CancelledAt,
            order.CancellationReason);
}
