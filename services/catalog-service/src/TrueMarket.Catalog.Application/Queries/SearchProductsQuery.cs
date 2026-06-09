using MediatR;
using TrueMarket.Catalog.Application.Interfaces;

namespace TrueMarket.Catalog.Application.Queries;

public sealed record SearchProductsQuery(
    string? Query,
    string? Category,
    int Page = 1,
    int PageSize = 20
) : IRequest<IReadOnlyList<ProductDocument>>;
