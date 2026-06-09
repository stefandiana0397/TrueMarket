using MediatR;

namespace TrueMarket.Order.Application.Commands;

public sealed record CancelOrderCommand(
    Guid OrderId,
    Guid RequestedByUserId,
    string Reason
) : IRequest<CancelOrderResult>;

public sealed record CancelOrderResult(
    bool IsSuccess,
    string? Error
);
