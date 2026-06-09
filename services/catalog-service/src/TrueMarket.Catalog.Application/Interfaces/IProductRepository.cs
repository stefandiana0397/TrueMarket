using TrueMarket.Catalog.Domain.Aggregates;

namespace TrueMarket.Catalog.Application.Interfaces;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid productId, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetBySellerIdAsync(Guid sellerId, CancellationToken ct = default);
    Task AddAsync(Product product, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
