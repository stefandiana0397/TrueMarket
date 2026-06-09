namespace TrueMarket.Contracts.Events;

public sealed record PaymentSucceededEvent(
    Guid PaymentId,
    Guid OrderId,
    Guid BuyerId,
    decimal Amount,
    string Currency,
    string PaymentIntentId,
    string PaymentMethodType,
    DateTime ProcessedAt
);

public sealed record PaymentFailedEvent(
    Guid PaymentId,
    Guid OrderId,
    Guid BuyerId,
    decimal Amount,
    string Currency,
    string FailureCode,
    string FailureMessage,
    DateTime FailedAt
);
