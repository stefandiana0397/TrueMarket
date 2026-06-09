using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TrueMarket.Order.Application.Interfaces;

namespace TrueMarket.Order.Infrastructure.Messaging;

public sealed class MassTransitEventPublisher : IEventPublisher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MassTransitEventPublisher> _logger;

    public MassTransitEventPublisher(IServiceProvider serviceProvider, ILogger<MassTransitEventPublisher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task PublishAsync<T>(T message, string topic, CancellationToken cancellationToken = default)
        where T : class
    {
        _logger.LogDebug("Publishing {EventType} to Kafka topic {Topic}", typeof(T).Name, topic);

        var producer = _serviceProvider.GetRequiredService<ITopicProducer<T>>();
        await producer.Produce(message, cancellationToken);

        _logger.LogInformation("Published {EventType} to Kafka topic {Topic}", typeof(T).Name, topic);
    }
}
