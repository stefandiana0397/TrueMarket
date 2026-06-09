using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using TrueMarket.Fulfillment.Domain.Aggregates;

namespace TrueMarket.Fulfillment.Application.Commands;

public interface ICarrierClient
{
    Task<CarrierShipmentResult> CreateShipmentAsync(
        Guid orderId, AddressInfo destination, CancellationToken ct = default);
}

public sealed record AddressInfo(string Street, string City, string State, string PostalCode, string Country);

public sealed record CarrierShipmentResult(
    string TrackingNumber, string TrackingUrl, DateTime EstimatedDelivery);

public interface IShipmentRepository
{
    Task AddAsync(Shipment shipment, CancellationToken ct = default);
    Task<Shipment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Shipment?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default);
    Task<IReadOnlyList<Shipment>> GetByStatusAsync(ShipmentStatus status, CancellationToken ct = default);
    Task UpdateAsync(Shipment shipment, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IFulfillmentEventPublisher
{
    Task PublishAsync<T>(T evt, string topic, CancellationToken ct = default) where T : class;
}

public sealed record CreateShipmentCommand(
    Guid OrderId,
    AddressInfo Destination
) : IRequest<CreateShipmentResult>;

public sealed record CreateShipmentResult(bool IsSuccess, Guid? ShipmentId, string? Error);

public sealed class CreateShipmentCommandHandler : IRequestHandler<CreateShipmentCommand, CreateShipmentResult>
{
    private readonly ICarrierClient _carrier;
    private readonly IShipmentRepository _repository;
    private readonly IFulfillmentEventPublisher _publisher;
    private readonly ILogger<CreateShipmentCommandHandler> _logger;

    public CreateShipmentCommandHandler(
        ICarrierClient carrier, IShipmentRepository repository,
        IFulfillmentEventPublisher publisher, ILogger<CreateShipmentCommandHandler> logger)
    {
        _carrier = carrier;
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<CreateShipmentResult> Handle(CreateShipmentCommand command, CancellationToken ct)
    {
        try
        {
            var carrierResult = await _carrier.CreateShipmentAsync(command.OrderId, command.Destination, ct);

            var shipment = Shipment.Create(
                command.OrderId, "UPS", carrierResult.TrackingNumber,
                carrierResult.TrackingUrl, carrierResult.EstimatedDelivery);

            await _repository.AddAsync(shipment, ct);
            await _repository.SaveChangesAsync(ct);

            var evt = new ShipmentCreatedEvent(
                shipment.Id, command.OrderId, "UPS", carrierResult.TrackingNumber,
                carrierResult.TrackingUrl, carrierResult.EstimatedDelivery, DateTime.UtcNow);

            await _publisher.PublishAsync(evt, "shipment.created", ct);

            _logger.LogInformation("Shipment {ShipmentId} created for order {OrderId}. Tracking: {Tracking}",
                shipment.Id, command.OrderId, carrierResult.TrackingNumber);

            return new CreateShipmentResult(true, shipment.Id, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create shipment for order {OrderId}", command.OrderId);
            return new CreateShipmentResult(false, null, ex.Message);
        }
    }
}
