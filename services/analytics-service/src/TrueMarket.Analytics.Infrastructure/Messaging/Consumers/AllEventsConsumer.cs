using MassTransit;
using Microsoft.Extensions.Logging;
using TrueMarket.Analytics.Infrastructure.Storage;
using TrueMarket.Contracts.Events;

namespace TrueMarket.Analytics.Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumes all marketplace events and writes them to S3 for analytics.
/// Each event is stored as a partitioned JSON file queryable via Athena.
/// </summary>
public sealed class OrderPlacedAnalyticsConsumer : IConsumer<OrderPlacedEvent>
{
    private readonly IEventWriter _writer;
    private readonly ILogger<OrderPlacedAnalyticsConsumer> _logger;

    public OrderPlacedAnalyticsConsumer(IEventWriter writer, ILogger<OrderPlacedAnalyticsConsumer> logger)
    {
        _writer = writer;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderPlacedEvent> context)
    {
        _logger.LogDebug("Analytics: persisting OrderPlacedEvent for order {OrderId}", context.Message.OrderId);
        await _writer.WriteEventAsync(context.Message, "order-placed", context.CancellationToken);
    }
}

public sealed class PaymentSucceededAnalyticsConsumer : IConsumer<PaymentSucceededEvent>
{
    private readonly IEventWriter _writer;
    private readonly ILogger<PaymentSucceededAnalyticsConsumer> _logger;

    public PaymentSucceededAnalyticsConsumer(IEventWriter writer, ILogger<PaymentSucceededAnalyticsConsumer> logger)
    {
        _writer = writer;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentSucceededEvent> context)
    {
        _logger.LogDebug("Analytics: persisting PaymentSucceededEvent for order {OrderId}", context.Message.OrderId);
        await _writer.WriteEventAsync(context.Message, "payment-succeeded", context.CancellationToken);
    }
}

public sealed class OrderCancelledAnalyticsConsumer : IConsumer<OrderCancelledEvent>
{
    private readonly IEventWriter _writer;

    public OrderCancelledAnalyticsConsumer(IEventWriter writer) => _writer = writer;

    public async Task Consume(ConsumeContext<OrderCancelledEvent> context) =>
        await _writer.WriteEventAsync(context.Message, "order-cancelled", context.CancellationToken);
}

public sealed class ShipmentCreatedAnalyticsConsumer : IConsumer<ShipmentCreatedEvent>
{
    private readonly IEventWriter _writer;

    public ShipmentCreatedAnalyticsConsumer(IEventWriter writer) => _writer = writer;

    public async Task Consume(ConsumeContext<ShipmentCreatedEvent> context) =>
        await _writer.WriteEventAsync(context.Message, "shipment-created", context.CancellationToken);
}
