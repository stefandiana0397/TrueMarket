using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrueMarket.Catalog.Application.Commands;
using TrueMarket.Catalog.Application.Interfaces;
using TrueMarket.Catalog.Application.Queries;

namespace TrueMarket.Catalog.Api.Endpoints;

public static class ProductEndpoints
{
    public static WebApplication MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        group.MapGet("/", SearchProductsAsync)
            .WithName("SearchProducts")
            .Produces<IReadOnlyList<ProductDocument>>(200);

        group.MapGet("/{id:guid}", GetProductAsync)
            .WithName("GetProduct")
            .Produces<ProductDocument>(200)
            .Produces(404);

        group.MapPost("/", CreateProductAsync)
            .WithName("CreateProduct")
            .RequireAuthorization()
            .Produces<CreateProductResponse>(201)
            .Produces<ValidationProblemDetails>(422);

        group.MapDelete("/{id:guid}", DeleteProductAsync)
            .WithName("DeleteProduct")
            .RequireAuthorization()
            .Produces(204)
            .Produces(404);

        return app;
    }

    private static async Task<IResult> SearchProductsAsync(
        IMediator mediator,
        CancellationToken ct,
        [FromQuery] string? q = null,
        [FromQuery] string? category = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var results = await mediator.Send(new SearchProductsQuery(q, category, page, pageSize), ct);
        return Results.Ok(results);
    }

    private static async Task<IResult> GetProductAsync(
        Guid id,
        ISearchService searchService,
        CancellationToken ct)
    {
        var results = await searchService.SearchAsync($"id:{id}", null, 1, 1, ct);
        var product = results.FirstOrDefault(p => p.Id == id);
        return product is null ? Results.NotFound() : Results.Ok(product);
    }

    private static async Task<IResult> CreateProductAsync(
        [FromBody] CreateProductRequest request,
        IMediator mediator,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        var sellerId = Guid.TryParse(user.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
        if (sellerId == Guid.Empty) return Results.Problem("Seller identity not found.", statusCode: 401);

        var command = new CreateProductCommand(
            sellerId, request.Name, request.Description,
            request.Price, request.Currency, request.Category, request.Tags, request.ImageUrl);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Results.Created($"/api/products/{result.ProductId}", new CreateProductResponse(result.ProductId!.Value))
            : Results.Problem(result.Error, statusCode: 422);
    }

    private static async Task<IResult> DeleteProductAsync(
        Guid id,
        ISearchService searchService,
        IMediator mediator,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        await searchService.DeleteProductAsync(id, ct);
        return Results.NoContent();
    }
}

public sealed record CreateProductRequest(
    string Name,
    string Description,
    decimal Price,
    string Currency,
    string Category,
    IReadOnlyList<string> Tags,
    string? ImageUrl
);

public sealed record CreateProductResponse(Guid ProductId);
