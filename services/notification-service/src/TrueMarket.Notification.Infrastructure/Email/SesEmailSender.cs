using Amazon;
using Amazon.SimpleEmail;
using Amazon.SimpleEmail.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TrueMarket.Notification.Application.Email;

namespace TrueMarket.Notification.Infrastructure.Email;

public sealed class SesEmailSender : IEmailSender
{
    private readonly IAmazonSimpleEmailService _sesClient;
    private readonly string _fromAddress;
    private readonly ILogger<SesEmailSender> _logger;

    public SesEmailSender(IConfiguration config, ILogger<SesEmailSender> logger)
    {
        _logger = logger;
        _fromAddress = config["Ses:FromAddress"] ?? "noreply@truemarketplace.com";

        var region = config["AWS:Region"] ?? "us-east-1";
        var serviceUrl = config["AWS:ServiceURL"];

        var awsConfig = new AmazonSimpleEmailServiceConfig
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(region)
        };

        if (!string.IsNullOrWhiteSpace(serviceUrl))
            awsConfig.ServiceURL = serviceUrl;

        _sesClient = new AmazonSimpleEmailServiceClient(awsConfig);
    }

    public async Task SendAsync(
        string to, string toName, string subject, string htmlBody,
        string? textBody = null, CancellationToken ct = default)
    {
        var request = new SendEmailRequest
        {
            Source = $"TrueMarketplace <{_fromAddress}>",
            Destination = new Destination { ToAddresses = [$"{toName} <{to}>"] },
            Message = new Message
            {
                Subject = new Content(subject),
                Body = new Body
                {
                    Html = new Content(htmlBody),
                    Text = textBody is not null ? new Content(textBody) : null
                }
            }
        };

        try
        {
            var response = await _sesClient.SendEmailAsync(request, ct);
            _logger.LogInformation("Email sent to {To}. MessageId={MessageId}", to, response.MessageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}", to);
            throw;
        }
    }
}
