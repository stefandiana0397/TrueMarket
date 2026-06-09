using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stripe;
using TrueMarket.Payment.Application.Commands;

namespace TrueMarket.Payment.Infrastructure.Stripe;

public sealed class StripeOptions
{
    public string SecretKey { get; init; } = string.Empty;
    public string WebhookSecret { get; init; } = string.Empty;
}

public sealed class StripePaymentGateway : IPaymentGateway
{
    private readonly PaymentIntentService _intentService;
    private readonly RefundService _refundService;
    private readonly ILogger<StripePaymentGateway> _logger;

    public StripePaymentGateway(IOptions<StripeOptions> options, ILogger<StripePaymentGateway> logger)
    {
        StripeConfiguration.ApiKey = options.Value.SecretKey;
        _intentService = new PaymentIntentService();
        _refundService = new RefundService();
        _logger = logger;
    }

    public async Task<PaymentGatewayResult> ChargeAsync(
        string paymentMethodId, decimal amount, string currency, string orderId, CancellationToken ct = default)
    {
        try
        {
            // Convert amount to smallest currency unit (cents for USD)
            var amountInCents = (long)(amount * 100);

            var options = new PaymentIntentCreateOptions
            {
                Amount = amountInCents,
                Currency = currency.ToLowerInvariant(),
                PaymentMethod = paymentMethodId,
                Confirm = true,
                ReturnUrl = "https://truemarketplace.com/checkout/confirm",
                Metadata = new Dictionary<string, string>
                {
                    ["orderId"] = orderId,
                    ["source"] = "truemarketplace"
                }
            };

            var intent = await _intentService.CreateAsync(options, cancellationToken: ct);

            return intent.Status switch
            {
                "succeeded" => new PaymentGatewayResult(true, intent.Id, null, null),
                "requires_action" => new PaymentGatewayResult(false, intent.Id, "requires_action",
                    "Additional authentication required."),
                _ => new PaymentGatewayResult(false, null, intent.Status, "Payment was not confirmed.")
            };
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe charge failed: {Code}", ex.StripeError?.Code);
            return new PaymentGatewayResult(false, null, ex.StripeError?.Code ?? "stripe_error", ex.Message);
        }
    }

    public async Task<string> RefundAsync(string paymentIntentId, CancellationToken ct = default)
    {
        var options = new RefundCreateOptions
        {
            PaymentIntent = paymentIntentId,
            Reason = RefundReasons.RequestedByCustomer
        };

        var refund = await _refundService.CreateAsync(options, cancellationToken: ct);

        if (refund.Status != "succeeded")
            throw new InvalidOperationException($"Refund not succeeded: {refund.Status}");

        return refund.Id;
    }
}
