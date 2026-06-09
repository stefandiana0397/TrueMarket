using Microsoft.Extensions.Logging;
using TrueMarket.Payment.Application.Commands;

namespace TrueMarket.Payment.Infrastructure.Dev;

/// <summary>
/// Dev-mode payment gateway. Succeeds for orders ≤ $200, declines above.
/// Replaces StripePaymentGateway when ASPNETCORE_ENVIRONMENT=Development.
/// </summary>
public sealed class DevPaymentGateway : IPaymentGateway
{
    private const decimal MaxAmount = 200m;
    private readonly ILogger<DevPaymentGateway> _logger;

    public DevPaymentGateway(ILogger<DevPaymentGateway> logger) => _logger = logger;

    public Task<PaymentGatewayResult> ChargeAsync(
        string paymentMethodId, decimal amount, string currency,
        string orderId, CancellationToken ct = default)
    {
        if (amount > MaxAmount)
        {
            _logger.LogInformation("[DEV] Payment declined for order {OrderId}: ${Amount} exceeds ${Max}",
                orderId, amount, MaxAmount);
            return Task.FromResult(new PaymentGatewayResult(
                false, null, "card_declined",
                $"Dev gateway: order total ${amount} exceeds the ${MaxAmount} limit."));
        }

        var fakeIntentId = $"dev_pi_{Guid.NewGuid():N}";
        _logger.LogInformation("[DEV] Payment approved for order {OrderId}: ${Amount} {Currency} → {IntentId}",
            orderId, amount, currency, fakeIntentId);
        return Task.FromResult(new PaymentGatewayResult(true, fakeIntentId, null, null));
    }

    public Task<string> RefundAsync(string paymentIntentId, CancellationToken ct = default)
    {
        var fakeRefundId = $"dev_re_{Guid.NewGuid():N}";
        _logger.LogInformation("[DEV] Refund issued for intent {IntentId} → {RefundId}", paymentIntentId, fakeRefundId);
        return Task.FromResult(fakeRefundId);
    }
}
