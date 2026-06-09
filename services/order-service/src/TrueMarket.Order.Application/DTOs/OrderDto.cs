using TrueMarket.Order.Domain.Enums;

namespace TrueMarket.Order.Application.DTOs;

public sealed record OrderDto(
    Guid Id,
    Guid BuyerId,
    OrderStatus Status,
    decimal TotalAmount,
    string Currency,
    AddressDto ShippingAddress,
    IReadOnlyList<OrderItemDto> Items,
    DateTime PlacedAt,
    DateTime? ConfirmedAt,
    DateTime? CancelledAt,
    string? CancellationReason
);

public sealed record OrderItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    string Currency
);

public sealed record AddressDto(
    string Street,
    string City,
    string State,
    string PostalCode,
    string Country
);
