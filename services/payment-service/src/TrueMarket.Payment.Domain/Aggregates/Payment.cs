using TrueMarket.Payment.Domain.Enums;

namespace TrueMarket.Payment.Domain.Aggregates;

public sealed class Payment
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid OrderId { get; private init; }
    public Guid BuyerId { get; private init; }
    public decimal Amount { get; private init; }
    public string Currency { get; private init; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public string? PaymentIntentId { get; private set; }
    public string? FailureCode { get; private set; }
    public string? FailureMessage { get; private set; }
    public string? RefundId { get; private set; }
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private Payment() { }

    public static Payment Create(Guid orderId, Guid buyerId, decimal amount, string currency)
    {
        if (orderId == Guid.Empty) throw new ArgumentException("OrderId required.");
        if (buyerId == Guid.Empty) throw new ArgumentException("BuyerId required.");
        if (amount <= 0) throw new ArgumentException("Amount must be positive.");

        return new Payment
        {
            OrderId = orderId,
            BuyerId = buyerId,
            Amount = amount,
            Currency = currency.ToUpperInvariant(),
            Status = PaymentStatus.Pending
        };
    }

    public void MarkProcessing(string paymentIntentId)
    {
        Status = PaymentStatus.Processing;
        PaymentIntentId = paymentIntentId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkSucceeded()
    {
        Status = PaymentStatus.Succeeded;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkFailed(string failureCode, string failureMessage)
    {
        Status = PaymentStatus.Failed;
        FailureCode = failureCode;
        FailureMessage = failureMessage;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkRefunded(string refundId)
    {
        Status = PaymentStatus.Refunded;
        RefundId = refundId;
        UpdatedAt = DateTime.UtcNow;
    }
}
