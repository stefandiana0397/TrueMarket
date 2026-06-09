using MediatR;
using TrueMarket.Order.Application.DTOs;

namespace TrueMarket.Order.Application.Commands;

public sealed record PlaceOrderCommand(
    Guid BuyerId,
    IReadOnlyList<PlaceOrderItemRequest> Items,
    AddressDto ShippingAddress
) : IRequest<PlaceOrderResult>;

public sealed record PlaceOrderItemRequest(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    string Currency
);

public sealed record PlaceOrderResult(
    bool IsSuccess,
    Guid? OrderId,
    string? Error
);
