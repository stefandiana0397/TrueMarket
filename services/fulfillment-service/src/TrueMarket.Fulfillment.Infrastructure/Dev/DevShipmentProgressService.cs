using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Fulfillment.Application.Commands;
using TrueMarket.Fulfillment.Domain.Aggregates;
using TrueMarket.Fulfillment.Infrastructure.Persistence;

namespace TrueMarket.Fulfillment.Infrastructure.Dev;

/// <summary>
/// Dev-only background service that simulates carrier status updates.
/// Created shipments advance to Shipped after 20s, then to Delivered after another 20s.
/// </summary>
public sealed class DevShipmentProgressService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<DevShipmentProgressService> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ShipDelay = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan DeliverDelay = TimeSpan.FromSeconds(20);

    public DevShipmentProgressService(IServiceProvider services, ILogger<DevShipmentProgressService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("[DEV] ShipmentProgressService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(Interval, stoppingToken);
            try
            {
                await AdvanceShipmentsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "[DEV] Error advancing shipment statuses");
            }
        }
    }

    private async Task AdvanceShipmentsAsync(CancellationToken ct)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FulfillmentDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IFulfillmentEventPublisher>();

        var now = DateTime.UtcNow;

        // Created → Shipped
        var toShip = await scope.ServiceProvider.GetRequiredService<IShipmentRepository>()
            .GetByStatusAsync(ShipmentStatus.Created, ct);

        foreach (var shipment in toShip.Where(s => now - s.CreatedAt >= ShipDelay))
        {
            shipment.MarkShipped();
            db.Shipments.Update(shipment);
            await db.SaveChangesAsync(ct);

            var evt = new ShipmentShippedEvent(
                shipment.Id, shipment.OrderId, shipment.CarrierName,
                shipment.TrackingNumber, shipment.TrackingUrl, now);

            await publisher.PublishAsync(evt, "shipment.shipped", ct);
            _logger.LogInformation("[DEV] Shipment {ShipmentId} marked Shipped for order {OrderId}", shipment.Id, shipment.OrderId);
        }

        // Shipped → Delivered (re-query after updates)
        var toDeliver = await scope.ServiceProvider.GetRequiredService<IShipmentRepository>()
            .GetByStatusAsync(ShipmentStatus.Shipped, ct);

        foreach (var shipment in toDeliver.Where(s => now - s.CreatedAt >= ShipDelay + DeliverDelay))
        {
            shipment.MarkDelivered("DEV-SIGNATURE");
            db.Shipments.Update(shipment);
            await db.SaveChangesAsync(ct);

            var evt = new ShipmentDeliveredEvent(shipment.Id, shipment.OrderId, now, "DEV-SIGNATURE");
            await publisher.PublishAsync(evt, "shipment.delivered", ct);
            _logger.LogInformation("[DEV] Shipment {ShipmentId} marked Delivered for order {OrderId}", shipment.Id, shipment.OrderId);
        }
    }
}
