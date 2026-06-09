using MassTransit;
using Microsoft.Extensions.Logging;
using TrueMarket.Catalog.Application.Interfaces;

namespace TrueMarket.Catalog.Infrastructure.Messaging.Consumers;

/// <summary>
/// Listens for product-created internal events and re-indexes into OpenSearch.
/// Useful for eventual consistency when the initial index write fails.
/// </summary>
public sealed class ProductCreatedIndexer : IConsumer<ProductIndexRequest>
{
    private readonly ISearchService _searchService;
    private readonly ILogger<ProductCreatedIndexer> _logger;

    public ProductCreatedIndexer(ISearchService searchService, ILogger<ProductCreatedIndexer> logger)
    {
        _searchService = searchService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ProductIndexRequest> context)
    {
        var msg = context.Message;
        _logger.LogInformation("Re-indexing product {ProductId} into OpenSearch", msg.ProductId);

        var doc = new ProductDocument(
            msg.ProductId, msg.SellerId, msg.Name, msg.Description,
            msg.Price, msg.Currency, msg.Category, msg.Tags, msg.ImageUrl, true, msg.CreatedAt);

        await _searchService.IndexProductAsync(doc, context.CancellationToken);
    }
}

public sealed record ProductIndexRequest(
    Guid ProductId,
    Guid SellerId,
    string Name,
    string Description,
    decimal Price,
    string Currency,
    string Category,
    IReadOnlyList<string> Tags,
    string? ImageUrl,
    DateTime CreatedAt
);
