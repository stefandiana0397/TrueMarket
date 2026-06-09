using Microsoft.Extensions.Logging;
using OpenSearch.Client;
using TrueMarket.Catalog.Application.Interfaces;

namespace TrueMarket.Catalog.Infrastructure.Search;

public sealed class OpenSearchProductService : ISearchService
{
    private const string IndexName = "products";
    private readonly IOpenSearchClient _client;
    private readonly ILogger<OpenSearchProductService> _logger;

    public OpenSearchProductService(IOpenSearchClient client, ILogger<OpenSearchProductService> logger)
    {
        _client = client;
        _logger = logger;
        EnsureIndexExists().GetAwaiter().GetResult();
    }

    public async Task IndexProductAsync(ProductDocument document, CancellationToken ct = default)
    {
        var response = await _client.IndexAsync(document, idx => idx
            .Index(IndexName)
            .Id(document.Id.ToString()), ct);

        if (!response.IsValid)
        {
            _logger.LogError("Failed to index product {ProductId}: {Error}", document.Id, response.ServerError?.Error?.Reason);
            throw new InvalidOperationException($"OpenSearch indexing failed: {response.ServerError?.Error?.Reason}");
        }

        _logger.LogDebug("Indexed product {ProductId} '{Name}'", document.Id, document.Name);
    }

    public async Task<IReadOnlyList<ProductDocument>> SearchAsync(
        string query, string? category, int page, int pageSize, CancellationToken ct = default)
    {
        var from = (page - 1) * pageSize;

        var response = await _client.SearchAsync<ProductDocument>(s => s
            .Index(IndexName)
            .From(from)
            .Size(pageSize)
            .Query(q =>
            {
                var mustClauses = new List<QueryContainer>();

                // Only show active products
                mustClauses.Add(q.Term(t => t.Field(f => f.IsActive).Value(true)));

                if (query != "*")
                {
                    mustClauses.Add(q.MultiMatch(mm => mm
                        .Fields(f => f
                            .Field(p => p.Name, boost: 3)
                            .Field(p => p.Description, boost: 1)
                            .Field(p => p.Tags, boost: 2))
                        .Query(query)
                        .Type(TextQueryType.BestFields)
                        .Fuzziness(Fuzziness.Auto)));
                }

                if (!string.IsNullOrWhiteSpace(category))
                    mustClauses.Add(q.Term(t => t.Field(f => f.Category).Value(category.ToLowerInvariant())));

                return q.Bool(b => b.Must(mustClauses.ToArray()));
            })
            .Sort(ss => ss
                .Descending(SortSpecialField.Score)
                .Descending(f => f.CreatedAt)), ct);

        if (!response.IsValid)
        {
            _logger.LogError("OpenSearch search failed: {Error}", response.ServerError?.Error?.Reason);
            return [];
        }

        return response.Documents.ToList().AsReadOnly();
    }

    public async Task DeleteProductAsync(Guid productId, CancellationToken ct = default)
    {
        var response = await _client.DeleteAsync<ProductDocument>(productId.ToString(),
            d => d.Index(IndexName), ct);

        if (!response.IsValid && response.Result != Result.NotFound)
        {
            _logger.LogError("Failed to delete product {ProductId} from index", productId);
        }
    }

    private async Task EnsureIndexExists()
    {
        var existsResponse = await _client.Indices.ExistsAsync(IndexName);
        if (existsResponse.Exists) return;

        var createResponse = await _client.Indices.CreateAsync(IndexName, c => c
            .Map<ProductDocument>(m => m
                .AutoMap()
                .Properties(p => p
                    .Keyword(k => k.Name(n => n.Category))
                    .Keyword(k => k.Name(n => n.Currency))
                    .Text(t => t.Name(n => n.Name).Analyzer("standard"))
                    .Text(t => t.Name(n => n.Description).Analyzer("standard"))
                    .Keyword(k => k.Name(n => n.Tags))
                    .Boolean(b => b.Name(n => n.IsActive))
                    .Date(d => d.Name(n => n.CreatedAt))
                ))
            .Settings(s => s
                .NumberOfShards(2)
                .NumberOfReplicas(1)));

        if (!createResponse.IsValid)
            _logger.LogWarning("Could not create OpenSearch index '{Index}': {Reason}", IndexName, createResponse.ServerError?.Error?.Reason);
    }
}
