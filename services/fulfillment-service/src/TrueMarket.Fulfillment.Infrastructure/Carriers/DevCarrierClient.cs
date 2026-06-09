using Microsoft.Extensions.Logging;
using TrueMarket.Fulfillment.Application.Commands;

namespace TrueMarket.Fulfillment.Infrastructure.Carriers;

/// <summary>
/// Dev-mode carrier client. Returns a fake tracking number without calling UPS.
/// Replaces UpsCarrierClient when ASPNETCORE_ENVIRONMENT=Development.
/// </summary>
public sealed class DevCarrierClient : ICarrierClient
{
    private readonly ILogger<DevCarrierClient> _logger;

    public DevCarrierClient(ILogger<DevCarrierClient> logger) => _logger = logger;

    public Task<CarrierShipmentResult> CreateShipmentAsync(
        Guid orderId, AddressInfo destination, CancellationToken ct = default)
    {
        var trackingNumber = $"DEV{Guid.NewGuid():N}".ToUpper()[..18];
        var trackingUrl = $"https://www.ups.com/track?tracknum={trackingNumber}";
        var estimatedDelivery = DateTime.UtcNow.AddBusinessDays(5);

        _logger.LogInformation("[DEV] Shipment created for order {OrderId}. Tracking: {Tracking}",
            orderId, trackingNumber);

        return Task.FromResult(new CarrierShipmentResult(trackingNumber, trackingUrl, estimatedDelivery));
    }
}
