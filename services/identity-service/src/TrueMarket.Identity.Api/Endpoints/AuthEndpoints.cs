using MediatR;
using Microsoft.AspNetCore.Mvc;
using TrueMarket.Identity.Application.Commands;
using TrueMarket.Identity.Infrastructure.Cognito;

namespace TrueMarket.Identity.Api.Endpoints;

public static class AuthEndpoints
{
    public static WebApplication MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/register", RegisterAsync)
            .WithName("Register")
            .AllowAnonymous()
            .Produces<RegisterResponse>(201)
            .Produces<ValidationProblemDetails>(422);

        group.MapPost("/login", LoginAsync)
            .WithName("Login")
            .AllowAnonymous()
            .Produces<LoginResponse>(200)
            .Produces<ProblemDetails>(401);

        group.MapPost("/refresh", RefreshAsync)
            .WithName("RefreshToken")
            .AllowAnonymous()
            .Produces<RefreshResponse>(200)
            .Produces<ProblemDetails>(401);

        return app;
    }

    private static async Task<IResult> RegisterAsync(
        [FromBody] RegisterRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            return Results.ValidationProblem(new Dictionary<string, string[]>
                { ["email"] = ["Email is required."] });

        var command = new RegisterUserCommand(request.Email, request.Password, request.Name);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Results.Created($"/api/users/{result.UserId}", new RegisterResponse(result.UserId!))
            : Results.Problem(result.Error, statusCode: 422);
    }

    private static async Task<IResult> LoginAsync(
        [FromBody] LoginRequest request,
        ICognitoIdentityProvider cognito,
        CancellationToken ct)
    {
        var result = await cognito.LoginAsync(request.Email, request.Password, ct);

        return result.IsSuccess
            ? Results.Ok(new LoginResponse(result.AccessToken!, result.IdToken!, result.RefreshToken!, result.ExpiresIn!.Value))
            : Results.Problem(result.Error, statusCode: 401);
    }

    private static async Task<IResult> RefreshAsync(
        [FromBody] RefreshRequest request,
        ICognitoIdentityProvider cognito,
        CancellationToken ct)
    {
        var result = await cognito.RefreshAsync(request.RefreshToken, ct);

        return result.IsSuccess
            ? Results.Ok(new RefreshResponse(result.AccessToken!, result.IdToken!, result.ExpiresIn!.Value))
            : Results.Problem(result.Error, statusCode: 401);
    }
}

public sealed record RegisterRequest(string Email, string Password, string Name);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);

public sealed record RegisterResponse(string UserId);
public sealed record LoginResponse(string AccessToken, string IdToken, string RefreshToken, int ExpiresIn);
public sealed record RefreshResponse(string AccessToken, string IdToken, int ExpiresIn);
