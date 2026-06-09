using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrueMarket.Order.Application.Commands;
using TrueMarket.Order.Application.DTOs;
using TrueMarket.Order.Application.Queries;

namespace TrueMarket.Order.Api.Endpoints;

public static class OrderEndpoints
{
    public static WebApplication MapOrderEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders")
            .WithTags("Orders")
            .RequireAuthorization();

        group.MapPost("/", PlaceOrderAsync)
            .WithName("PlaceOrder")
            .WithSummary("Place a new order")
            .Produces<PlaceOrderResponse>(StatusCodes.Status201Created)
            .Produces<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/{id:guid}", GetOrderAsync)
            .WithName("GetOrder")
            .WithSummary("Get order by ID")
            .Produces<OrderDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/", ListOrdersAsync)
            .WithName("ListOrders")
            .WithSummary("List orders for the authenticated buyer")
            .Produces<IReadOnlyList<OrderDto>>(StatusCodes.Status200OK);

        group.MapDelete("/{id:guid}", CancelOrderAsync)
            .WithName("CancelOrder")
            .WithSummary("Cancel an order")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest);

        return app;
    }

    private static async Task<IResult> PlaceOrderAsync(
        [FromBody] PlaceOrderRequest request,
        IMediator mediator,
        IValidator<PlaceOrderCommand> validator,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        var buyerId = GetBuyerId(user);
        if (buyerId == Guid.Empty)
            return Results.Problem("Unable to determine buyer identity.", statusCode: 401);

        var command = new PlaceOrderCommand(
            buyerId,
            request.Items.Select(i => new PlaceOrderItemRequest(
                i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Currency)).ToList(),
            new AddressDto(
                request.ShippingAddress.Street,
                request.ShippingAddress.City,
                request.ShippingAddress.State,
                request.ShippingAddress.PostalCode,
                request.ShippingAddress.Country));

        var validation = await validator.ValidateAsync(command, ct);
        if (!validation.IsValid)
        {
            return Results.ValidationProblem(validation.ToDictionary());
        }

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Results.Created($"/api/orders/{result.OrderId}", new PlaceOrderResponse(result.OrderId!.Value))
            : Results.Problem(result.Error, statusCode: 422);
    }

    private static async Task<IResult> GetOrderAsync(
        Guid id,
        IMediator mediator,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        var buyerId = GetBuyerId(user);
        var order = await mediator.Send(new GetOrderQuery(id, buyerId), ct);

        return order is null ? Results.NotFound() : Results.Ok(order);
    }

    private static async Task<IResult> ListOrdersAsync(
        IMediator mediator,
        ClaimsPrincipal user,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var buyerId = GetBuyerId(user);
        var orders = await mediator.Send(new ListOrdersQuery(buyerId, page, pageSize), ct);
        return Results.Ok(orders);
    }

    private static async Task<IResult> CancelOrderAsync(
        Guid id,
        [FromBody] CancelOrderRequest request,
        IMediator mediator,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        var buyerId = GetBuyerId(user);
        var command = new CancelOrderCommand(id, buyerId, request.Reason);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Results.NoContent()
            : Results.Problem(result.Error, statusCode: 400);
    }

    private static Guid GetBuyerId(ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}

// ── Request/Response models ───────────────────────────────────────────────────

public sealed record PlaceOrderRequest(
    IReadOnlyList<OrderItemRequest> Items,
    AddressRequest ShippingAddress
);

public sealed record OrderItemRequest(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    string Currency
);

public sealed record AddressRequest(
    string Street,
    string City,
    string State,
    string PostalCode,
    string Country
);

public sealed record PlaceOrderResponse(Guid OrderId);

public sealed record CancelOrderRequest(string Reason);
