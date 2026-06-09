using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrueMarket.Payment.Application.Commands;

namespace TrueMarket.Payment.Api.Endpoints;

public static class PaymentEndpoints
{
    public static WebApplication MapPaymentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/payments").WithTags("Payments").RequireAuthorization();

        group.MapPost("/", ProcessPaymentAsync)
            .WithName("ProcessPayment")
            .Produces<ProcessPaymentResult>(200)
            .Produces<ProblemDetails>(402);

        group.MapPost("/{id:guid}/refund", RefundPaymentAsync)
            .WithName("RefundPayment")
            .Produces(204)
            .Produces<ProblemDetails>(400);

        return app;
    }

    private static async Task<IResult> ProcessPaymentAsync(
        [FromBody] ProcessPaymentRequest request,
        IMediator mediator,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        var buyerId = Guid.TryParse(user.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
        if (buyerId == Guid.Empty) return Results.Problem("Buyer identity not found.", statusCode: 401);

        var command = new ProcessPaymentCommand(
            request.OrderId, buyerId, request.Amount, request.Currency, request.PaymentMethodId);

        var result = await mediator.Send(command, ct);
        return result.IsSuccess
            ? Results.Ok(result)
            : Results.Problem(result.Error, statusCode: 402);
    }

    private static async Task<IResult> RefundPaymentAsync(
        Guid id,
        [FromBody] RefundRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new RefundPaymentCommand(id, request.Reason), ct);
        return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 400);
    }
}

public sealed record ProcessPaymentRequest(
    Guid OrderId,
    decimal Amount,
    string Currency,
    string PaymentMethodId
);

public sealed record RefundRequest(string Reason);
