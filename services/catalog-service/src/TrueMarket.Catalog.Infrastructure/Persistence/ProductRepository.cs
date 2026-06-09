using Microsoft.EntityFrameworkCore;
using TrueMarket.Catalog.Application.Interfaces;
using TrueMarket.Catalog.Domain.Aggregates;

namespace TrueMarket.Catalog.Infrastructure.Persistence;

public sealed class ProductRepository : IProductRepository
{
    private readonly CatalogDbContext _context;

    public ProductRepository(CatalogDbContext context) => _context = context;

    public Task<Product?> GetByIdAsync(Guid productId, CancellationToken ct = default) =>
        _context.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);

    public async Task<IReadOnlyList<Product>> GetBySellerIdAsync(Guid sellerId, CancellationToken ct = default) =>
        await _context.Products.Where(p => p.SellerId == sellerId).ToListAsync(ct);

    public async Task AddAsync(Product product, CancellationToken ct = default) =>
        await _context.Products.AddAsync(product, ct);

    public Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        _context.Products.Update(product);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _context.SaveChangesAsync(ct);
}
