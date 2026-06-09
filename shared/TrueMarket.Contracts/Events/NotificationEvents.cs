namespace TrueMarket.Contracts.Events;

public sealed record NotificationRequestedEvent(
    Guid NotificationId,
    string RecipientEmail,
    string RecipientName,
    NotificationChannel Channel,
    string TemplateName,
    IReadOnlyDictionary<string, string> TemplateData,
    string? PhoneNumber,
    DateTime RequestedAt
);

public enum NotificationChannel
{
    Email,
    Sms,
    Push
}
