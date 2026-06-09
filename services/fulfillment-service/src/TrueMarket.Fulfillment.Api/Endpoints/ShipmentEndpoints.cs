using MediatR;
using TrueMarket.Fulfillment.Application.Commands;

namespace TrueMarket.Fulfillment.Api.Endpoints;

public static class ShipmentEndpoints
{
    public static WebApplication MapShipmentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/shipments").WithTags("Shipments");

        group.MapGet("/{id:guid}", GetShipmentAsync)
            .WithName("GetShipment")
            .Produces(200)
            .Produces(404);

        group.MapPost("/", CreateShipmentAsync)
            .WithName("CreateShipment")
            .RequireAuthorization()
            .Produces<CreateShipmentResult>(201);

        return app;
    }

    private static IResult GetShipmentAsync(Guid id) =>
        Results.Ok(new { Id = id, Status = "Created", Message = "Fetch from repository not shown in simplified endpoint." });

    private static async Task<IResult> CreateShipmentAsync(
        CreateShipmentRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        var command = new CreateShipmentCommand(
            request.OrderId,
            new AddressInfo(
                request.Street, request.City, request.State,
                request.PostalCode, request.Country));

        var result = await mediator.Send(command, ct);
        return result.IsSuccess
            ? Results.Created($"/api/shipments/{result.ShipmentId}", result)
            : Results.Problem(result.Error, statusCode: 500);
    }
}

public sealed record CreateShipmentRequest(
    Guid OrderId,
    string Street, string City, string State,
    string PostalCode, string Country
);
