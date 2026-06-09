using Microsoft.EntityFrameworkCore;
using TrueMarket.Fulfillment.Application.Commands;
using TrueMarket.Fulfillment.Domain.Aggregates;

namespace TrueMarket.Fulfillment.Infrastructure.Persistence;

public sealed class ShipmentRepository : IShipmentRepository
{
    private readonly FulfillmentDbContext _context;
    public ShipmentRepository(FulfillmentDbContext context) => _context = context;

    public async Task AddAsync(Shipment shipment, CancellationToken ct = default) =>
        await _context.Shipments.AddAsync(shipment, ct);

    public Task<Shipment?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _context.Shipments.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<Shipment?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default) =>
        _context.Shipments.FirstOrDefaultAsync(s => s.OrderId == orderId, ct);

    public async Task<IReadOnlyList<Shipment>> GetByStatusAsync(ShipmentStatus status, CancellationToken ct = default) =>
        await _context.Shipments.Where(s => s.Status == status).ToListAsync(ct);

    public Task UpdateAsync(Shipment shipment, CancellationToken ct = default)
    {
        _context.Shipments.Update(shipment);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _context.SaveChangesAsync(ct);
}
