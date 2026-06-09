using MediatR;

namespace TrueMarket.Order.Application.Commands;

public sealed record ConfirmOrderCommand(
    Guid OrderId,
    string PaymentIntentId
) : IRequest<ConfirmOrderResult>;

public sealed record ConfirmOrderResult(
    bool IsSuccess,
    string? Error
);
