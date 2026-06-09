using MediatR;
using Microsoft.AspNetCore.Mvc;
using TrueMarket.Inventory.Application.Commands;
using TrueMarket.Inventory.Infrastructure.Locking;

namespace TrueMarket.Inventory.Api.Endpoints;

public static class InventoryEndpoints
{
    public static WebApplication MapInventoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/inventory").WithTags("Inventory");

        group.MapGet("/{productId:guid}", GetStockAsync)
            .WithName("GetStock")
            .Produces<StockResponse>(200)
            .Produces(404);

        group.MapPost("/reserve", ReserveStockAsync)
            .WithName("ReserveStock")
            .RequireAuthorization()
            .Produces<ReserveStockResult>(200);

        group.MapPost("/{productId:guid}/set", SetStockAsync)
            .WithName("SetStock")
            .RequireAuthorization()
            .Produces(204);

        return app;
    }

    private static async Task<IResult> GetStockAsync(
        Guid productId,
        RedisInventoryLock redisLock,
        CancellationToken ct)
    {
        // Read from Redis — the authoritative real-time stock counter
        // A full implementation would also query the DB for committed stock
        return Results.Ok(new StockResponse(productId, 0, 0)); // simplified
    }

    private static async Task<IResult> ReserveStockAsync(
        [FromBody] ReserveStockRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        var command = new ReserveStockCommand(
            request.OrderId,
            request.Items.Select(i => new StockReservationItem(i.ProductId, i.Quantity)).ToList());

        var result = await mediator.Send(command, ct);
        return result.IsSuccess ? Results.Ok(result) : Results.Problem(result.Error, statusCode: 409);
    }

    private static async Task<IResult> SetStockAsync(
        Guid productId,
        [FromBody] SetStockRequest request,
        RedisInventoryLock redisLock,
        CancellationToken ct)
    {
        await redisLock.SetStockAsync(productId, request.Quantity);
        return Results.NoContent();
    }
}

public sealed record StockResponse(Guid ProductId, int QuantityAvailable, int QuantityReserved);
public sealed record ReserveStockRequest(Guid OrderId, IReadOnlyList<StockItem> Items);
public sealed record StockItem(Guid ProductId, int Quantity);
public sealed record SetStockRequest(int Quantity);
