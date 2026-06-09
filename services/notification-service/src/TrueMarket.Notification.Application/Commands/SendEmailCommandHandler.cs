using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Notification.Application.Email;

namespace TrueMarket.Notification.Application.Commands;

public sealed record SendEmailCommand(
    string To,
    string ToName,
    string Subject,
    string TemplateName,
    IReadOnlyDictionary<string, string> TemplateData
) : IRequest<bool>;

public sealed class SendEmailCommandHandler : IRequestHandler<SendEmailCommand, bool>
{
    private readonly IEmailSender _emailSender;
    private readonly ILogger<SendEmailCommandHandler> _logger;

    public SendEmailCommandHandler(IEmailSender emailSender, ILogger<SendEmailCommandHandler> logger)
    {
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<bool> Handle(SendEmailCommand command, CancellationToken ct)
    {
        var html = RenderTemplate(command.TemplateName, command.TemplateData);
        var text = RenderTextTemplate(command.TemplateName, command.TemplateData);

        try
        {
            await _emailSender.SendAsync(command.To, command.ToName, command.Subject, html, text, ct);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send {Template} email to {To}", command.TemplateName, command.To);
            return false;
        }
    }

    private static string RenderTemplate(string templateName, IReadOnlyDictionary<string, string> data)
    {
        return templateName switch
        {
            "order-confirmed" => $"""
                <html>
                <body style="font-family: Arial, sans-serif;">
                  <h1>Your order has been confirmed!</h1>
                  <p>Hi {data.GetValueOrDefault("customerName", "Valued Customer")},</p>
                  <p>Your order <strong>#{data.GetValueOrDefault("orderId", "")}</strong>
                     has been confirmed and is being prepared for shipment.</p>
                  <p>Total: <strong>{data.GetValueOrDefault("totalAmount", "")} {data.GetValueOrDefault("currency", "USD")}</strong></p>
                  <p>Estimated delivery: {data.GetValueOrDefault("estimatedDelivery", "5-7 business days")}</p>
                  <hr>
                  <small>TrueMarketplace &mdash; Your trusted marketplace</small>
                </body>
                </html>
                """,

            "payment-failed" => $"""
                <html>
                <body style="font-family: Arial, sans-serif;">
                  <h1>Payment failed for your order</h1>
                  <p>Hi {data.GetValueOrDefault("customerName", "Valued Customer")},</p>
                  <p>Unfortunately, the payment for your order
                     <strong>#{data.GetValueOrDefault("orderId", "")}</strong> could not be processed.</p>
                  <p>Reason: {data.GetValueOrDefault("failureReason", "Payment declined")}</p>
                  <p>Please <a href="https://truemarketplace.com/orders">retry your order</a>
                     with a different payment method.</p>
                </body>
                </html>
                """,

            "shipment-created" => $"""
                <html>
                <body style="font-family: Arial, sans-serif;">
                  <h1>Your order is on its way!</h1>
                  <p>Hi {data.GetValueOrDefault("customerName", "Valued Customer")},</p>
                  <p>Your order <strong>#{data.GetValueOrDefault("orderId", "")}</strong> has been shipped.</p>
                  <p>Tracking: <a href="{data.GetValueOrDefault("trackingUrl", "#")}">{data.GetValueOrDefault("trackingNumber", "")}</a></p>
                  <p>Estimated delivery: {data.GetValueOrDefault("estimatedDelivery", "")}</p>
                </body>
                </html>
                """,

            _ => $"<html><body><p>Notification: {templateName}</p></body></html>"
        };
    }

    private static string RenderTextTemplate(string templateName, IReadOnlyDictionary<string, string> data)
    {
        return templateName switch
        {
            "order-confirmed" => $"Your order #{data.GetValueOrDefault("orderId")} has been confirmed. Total: {data.GetValueOrDefault("totalAmount")} {data.GetValueOrDefault("currency")}",
            "payment-failed" => $"Payment failed for order #{data.GetValueOrDefault("orderId")}. Reason: {data.GetValueOrDefault("failureReason")}",
            "shipment-created" => $"Your order #{data.GetValueOrDefault("orderId")} has shipped. Tracking: {data.GetValueOrDefault("trackingNumber")}",
            _ => $"Notification: {templateName}"
        };
    }
}
