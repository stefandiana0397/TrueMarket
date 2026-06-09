namespace TrueMarket.Catalog.Application.Interfaces;

public interface ISearchService
{
    Task IndexProductAsync(ProductDocument document, CancellationToken ct = default);
    Task<IReadOnlyList<ProductDocument>> SearchAsync(string query, string? category, int page, int pageSize, CancellationToken ct = default);
    Task DeleteProductAsync(Guid productId, CancellationToken ct = default);
}

public sealed record ProductDocument(
    Guid Id,
    Guid SellerId,
    string Name,
    string Description,
    decimal Price,
    string Currency,
    string Category,
    IReadOnlyList<string> Tags,
    string? ImageUrl,
    bool IsActive,
    DateTime CreatedAt
);
