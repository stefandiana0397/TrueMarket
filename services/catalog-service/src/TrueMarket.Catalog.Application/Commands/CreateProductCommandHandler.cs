using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Catalog.Application.Interfaces;
using TrueMarket.Catalog.Domain.Aggregates;
using TrueMarket.Catalog.Domain.ValueObjects;

namespace TrueMarket.Catalog.Application.Commands;

public sealed class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, CreateProductResult>
{
    private readonly IProductRepository _repository;
    private readonly ISearchService _searchService;
    private readonly ILogger<CreateProductCommandHandler> _logger;

    public CreateProductCommandHandler(
        IProductRepository repository,
        ISearchService searchService,
        ILogger<CreateProductCommandHandler> logger)
    {
        _repository = repository;
        _searchService = searchService;
        _logger = logger;
    }

    public async Task<CreateProductResult> Handle(CreateProductCommand cmd, CancellationToken ct)
    {
        try
        {
            var price = ProductPrice.Of(cmd.Price, cmd.Currency);
            var product = Product.Create(cmd.SellerId, cmd.Name, cmd.Description, price, cmd.Category, cmd.Tags, cmd.ImageUrl);

            await _repository.AddAsync(product, ct);
            await _repository.SaveChangesAsync(ct);

            // Index into OpenSearch for full-text search
            var doc = new ProductDocument(
                product.Id, product.SellerId, product.Name, product.Description,
                product.Price.Amount, product.Price.Currency, product.Category,
                product.Tags, product.ImageUrl, product.IsActive, product.CreatedAt);

            await _searchService.IndexProductAsync(doc, ct);

            _logger.LogInformation("Product {ProductId} '{Name}' created by seller {SellerId}",
                product.Id, product.Name, product.SellerId);

            return new CreateProductResult(true, product.Id, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create product for seller {SellerId}", cmd.SellerId);
            return new CreateProductResult(false, null, ex.Message);
        }
    }
}
