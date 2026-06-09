using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;
using TrueMarket.Fulfillment.Application.Commands;

namespace TrueMarket.Fulfillment.Infrastructure.Carriers;

/// <summary>
/// UPS REST API carrier client.
/// Authenticates using OAuth2 client credentials and creates shipments via the UPS Shipping API.
/// </summary>
public sealed class UpsCarrierClient : ICarrierClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UpsCarrierClient> _logger;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _shipperNumber;
    private string? _accessToken;
    private DateTime _tokenExpiry;

    public UpsCarrierClient(HttpClient httpClient, IConfiguration config, ILogger<UpsCarrierClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _clientId = config["Ups:ClientId"] ?? throw new InvalidOperationException("Ups:ClientId not configured.");
        _clientSecret = config["Ups:ClientSecret"] ?? throw new InvalidOperationException("Ups:ClientSecret not configured.");
        _shipperNumber = config["Ups:ShipperNumber"] ?? "123456";
    }

    public async Task<CarrierShipmentResult> CreateShipmentAsync(
        Guid orderId, AddressInfo destination, CancellationToken ct = default)
    {
        await EnsureAuthenticatedAsync(ct);

        var payload = new
        {
            ShipmentRequest = new
            {
                Request = new { RequestOption = "nonvalidate" },
                Shipment = new
                {
                    Description = $"Order {orderId}",
                    Shipper = new
                    {
                        ShipperNumber = _shipperNumber,
                        Address = new
                        {
                            AddressLine = new[] { "123 Warehouse Blvd" },
                            City = "Louisville",
                            StateProvinceCode = "KY",
                            PostalCode = "40213",
                            CountryCode = "US"
                        }
                    },
                    ShipTo = new
                    {
                        Address = new
                        {
                            AddressLine = new[] { destination.Street },
                            City = destination.City,
                            StateProvinceCode = destination.State,
                            PostalCode = destination.PostalCode,
                            CountryCode = destination.Country
                        }
                    },
                    Service = new { Code = "03", Description = "UPS Ground" },
                    Package = new[]
                    {
                        new
                        {
                            PackagingType = new { Code = "02", Description = "Package" },
                            Dimensions = new { UnitOfMeasurement = new { Code = "IN" }, Length = "10", Width = "8", Height = "6" },
                            PackageWeight = new { UnitOfMeasurement = new { Code = "LBS" }, Weight = "2" }
                        }
                    }
                },
                LabelSpecification = new { LabelImageFormat = new { Code = "GIF" } }
            }
        };

        _httpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _accessToken);

        var response = await _httpClient.PostAsJsonAsync(
            "https://onlinetools.ups.com/api/shipments/v2403/ship", payload, ct);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("UPS API error: {StatusCode} {Body}", response.StatusCode, error);
            throw new HttpRequestException($"UPS API error: {response.StatusCode}");
        }

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;
        var trackingNumber = root
            .GetProperty("ShipmentResponse")
            .GetProperty("ShipmentResults")
            .GetProperty("PackageResults")[0]
            .GetProperty("TrackingNumber")
            .GetString() ?? $"TM-{Guid.NewGuid():N}";

        var trackingUrl = $"https://www.ups.com/track?tracknum={trackingNumber}";
        var estimatedDelivery = DateTime.UtcNow.AddBusinessDays(5);

        _logger.LogInformation("UPS shipment created for order {OrderId}. Tracking: {Tracking}",
            orderId, trackingNumber);

        return new CarrierShipmentResult(trackingNumber, trackingUrl, estimatedDelivery);
    }

    private async Task EnsureAuthenticatedAsync(CancellationToken ct)
    {
        if (_accessToken is not null && DateTime.UtcNow < _tokenExpiry)
            return;

        var content = new FormUrlEncodedContent([
            new("grant_type", "client_credentials"),
            new("client_id", _clientId),
            new("client_secret", _clientSecret)
        ]);

        var response = await _httpClient.PostAsync("https://onlinetools.ups.com/security/v1/oauth/token", content, ct);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        _accessToken = doc.RootElement.GetProperty("access_token").GetString();
        var expiresIn = doc.RootElement.GetProperty("expires_in").GetInt32();
        _tokenExpiry = DateTime.UtcNow.AddSeconds(expiresIn - 60);
    }
}

public static class DateTimeExtensions
{
    public static DateTime AddBusinessDays(this DateTime date, int days)
    {
        var result = date;
        var added = 0;
        while (added < days)
        {
            result = result.AddDays(1);
            if (result.DayOfWeek != DayOfWeek.Saturday && result.DayOfWeek != DayOfWeek.Sunday)
                added++;
        }
        return result;
    }
}
