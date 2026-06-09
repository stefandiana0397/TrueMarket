using MediatR;

namespace TrueMarket.Payment.Application.Commands;

public sealed record ProcessPaymentCommand(
    Guid OrderId,
    Guid BuyerId,
    decimal Amount,
    string Currency,
    string PaymentMethodId   // Stripe PaymentMethod ID from frontend
) : IRequest<ProcessPaymentResult>;

public sealed record ProcessPaymentResult(
    bool IsSuccess,
    Guid? PaymentId,
    string? PaymentIntentId,
    string? Error
);

public sealed record RefundPaymentCommand(
    Guid PaymentId,
    string Reason
) : IRequest<RefundPaymentResult>;

public sealed record RefundPaymentResult(bool IsSuccess, string? Error);
