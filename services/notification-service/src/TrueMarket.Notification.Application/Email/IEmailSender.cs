namespace TrueMarket.Notification.Application.Email;

public interface IEmailSender
{
    Task SendAsync(string to, string toName, string subject, string htmlBody, string? textBody = null, CancellationToken ct = default);
}
