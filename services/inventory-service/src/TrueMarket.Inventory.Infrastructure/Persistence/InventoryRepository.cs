using Microsoft.EntityFrameworkCore;
using TrueMarket.Inventory.Application.Commands;
using TrueMarket.Inventory.Domain.Aggregates;

namespace TrueMarket.Inventory.Infrastructure.Persistence;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly InventoryDbContext _context;
    public InventoryRepository(InventoryDbContext context) => _context = context;

    public Task<InventoryItem?> GetByProductIdAsync(Guid productId, CancellationToken ct = default) =>
        _context.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId, ct);

    public Task UpdateAsync(InventoryItem item, CancellationToken ct = default)
    {
        _context.InventoryItems.Update(item);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _context.SaveChangesAsync(ct);
}
