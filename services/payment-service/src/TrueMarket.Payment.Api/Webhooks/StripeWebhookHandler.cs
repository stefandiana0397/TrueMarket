using MediatR;
using Microsoft.Extensions.Options;
using Stripe;
using TrueMarket.Payment.Application.Commands;
using TrueMarket.Payment.Infrastructure.Stripe;

namespace TrueMarket.Payment.Api.Webhooks;

public static class StripeWebhookExtensions
{
    public static WebApplication MapStripeWebhook(this WebApplication app)
    {
        app.MapPost("/webhooks/stripe", HandleStripeWebhookAsync)
            .WithTags("Webhooks")
            .AllowAnonymous();

        return app;
    }

    private static async Task<IResult> HandleStripeWebhookAsync(
        HttpRequest request,
        IMediator mediator,
        IOptions<StripeOptions> stripeOptions,
        ILogger<Program> logger,
        CancellationToken ct)
    {
        string json;
        using (var reader = new StreamReader(request.Body))
            json = await reader.ReadToEndAsync(ct);

        var signature = request.Headers["Stripe-Signature"].ToString();
        Event stripeEvent;

        try
        {
            stripeEvent = EventUtility.ConstructEvent(json, signature, stripeOptions.Value.WebhookSecret);
        }
        catch (StripeException ex)
        {
            logger.LogWarning(ex, "Invalid Stripe webhook signature");
            return Results.BadRequest("Invalid signature.");
        }

        logger.LogInformation("Received Stripe event: {EventType}", stripeEvent.Type);

        switch (stripeEvent.Type)
        {
            case Events.PaymentIntentSucceeded:
            {
                var intent = (PaymentIntent)stripeEvent.Data.Object;
                if (intent.Metadata.TryGetValue("orderId", out var orderIdStr)
                    && Guid.TryParse(orderIdStr, out var orderId))
                {
                    logger.LogInformation("Stripe payment_intent.succeeded for order {OrderId}", orderId);
                    // The ProcessPaymentCommandHandler already handles this synchronously.
                    // Webhook is for async confirmation / reconciliation.
                }
                break;
            }

            case Events.PaymentIntentPaymentFailed:
            {
                var intent = (PaymentIntent)stripeEvent.Data.Object;
                logger.LogWarning("Stripe payment_intent.payment_failed for intent {IntentId}: {Code}",
                    intent.Id, intent.LastPaymentError?.Code);
                break;
            }

            case Events.ChargeRefunded:
            {
                var charge = (Charge)stripeEvent.Data.Object;
                logger.LogInformation("Stripe charge.refunded: {ChargeId}", charge.Id);
                break;
            }

            default:
                logger.LogDebug("Unhandled Stripe event type: {EventType}", stripeEvent.Type);
                break;
        }

        return Results.Ok();
    }
}
