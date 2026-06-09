using MediatR;

namespace TrueMarket.Catalog.Application.Commands;

public sealed record CreateProductCommand(
    Guid SellerId,
    string Name,
    string Description,
    decimal Price,
    string Currency,
    string Category,
    IReadOnlyList<string> Tags,
    string? ImageUrl
) : IRequest<CreateProductResult>;

public sealed record CreateProductResult(bool IsSuccess, Guid? ProductId, string? Error);
