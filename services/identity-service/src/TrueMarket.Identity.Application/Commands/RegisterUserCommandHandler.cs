using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Identity.Infrastructure.Cognito;

namespace TrueMarket.Identity.Application.Commands;

public sealed record RegisterUserCommand(
    string Email,
    string Password,
    string Name
) : IRequest<RegisterUserResult>;

public sealed record RegisterUserResult(bool IsSuccess, string? UserId, string? Error);

public sealed class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, RegisterUserResult>
{
    private readonly ICognitoIdentityProvider _cognito;
    private readonly ILogger<RegisterUserCommandHandler> _logger;

    public RegisterUserCommandHandler(ICognitoIdentityProvider cognito, ILogger<RegisterUserCommandHandler> logger)
    {
        _cognito = cognito;
        _logger = logger;
    }

    public async Task<RegisterUserResult> Handle(RegisterUserCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.Email))
            return new RegisterUserResult(false, null, "Email is required.");
        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
            return new RegisterUserResult(false, null, "Password must be at least 8 characters.");

        _logger.LogInformation("Registering user {Email}", command.Email);
        var result = await _cognito.RegisterAsync(command.Email, command.Password, command.Name, ct);

        return new RegisterUserResult(result.IsSuccess, result.UserId, result.Error);
    }
}
