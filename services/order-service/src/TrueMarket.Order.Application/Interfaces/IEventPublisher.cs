namespace TrueMarket.Order.Application.Interfaces;

public interface IEventPublisher
{
    Task PublishAsync<T>(T message, string topic, CancellationToken cancellationToken = default) where T : class;
}
