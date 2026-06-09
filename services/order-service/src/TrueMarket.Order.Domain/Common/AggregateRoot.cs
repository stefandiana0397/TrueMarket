namespace TrueMarket.Order.Domain.Common;

/// <summary>
/// Base class for aggregate roots. Carries a list of domain events that are
/// dispatched after the unit of work is committed.
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<object> _domainEvents = [];

    public Guid Id { get; protected init; } = Guid.NewGuid();
    public uint Version { get; protected set; }

    public IReadOnlyList<object> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(object domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
