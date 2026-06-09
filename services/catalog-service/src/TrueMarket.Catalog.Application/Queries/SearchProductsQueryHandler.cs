using MediatR;
using TrueMarket.Catalog.Application.Interfaces;

namespace TrueMarket.Catalog.Application.Queries;

public sealed class SearchProductsQueryHandler : IRequestHandler<SearchProductsQuery, IReadOnlyList<ProductDocument>>
{
    private readonly ISearchService _searchService;

    public SearchProductsQueryHandler(ISearchService searchService) => _searchService = searchService;

    public async Task<IReadOnlyList<ProductDocument>> Handle(SearchProductsQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var query = string.IsNullOrWhiteSpace(request.Query) ? "*" : request.Query;

        return await _searchService.SearchAsync(query, request.Category, page, pageSize, ct);
    }
}
