using Amazon;
using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace TrueMarket.Identity.Infrastructure.Cognito;

public interface ICognitoIdentityProvider
{
    Task<RegisterResult> RegisterAsync(string email, string password, string name, CancellationToken ct = default);
    Task<LoginResult> LoginAsync(string email, string password, CancellationToken ct = default);
    Task<RefreshResult> RefreshAsync(string refreshToken, CancellationToken ct = default);
}

public sealed record RegisterResult(bool IsSuccess, string? UserId, string? Error);
public sealed record LoginResult(bool IsSuccess, string? AccessToken, string? IdToken, string? RefreshToken, int? ExpiresIn, string? Error);
public sealed record RefreshResult(bool IsSuccess, string? AccessToken, string? IdToken, int? ExpiresIn, string? Error);

public sealed class CognitoIdentityProvider : ICognitoIdentityProvider
{
    private readonly IAmazonCognitoIdentityProvider _client;
    private readonly string _userPoolId;
    private readonly string _clientId;
    private readonly ILogger<CognitoIdentityProvider> _logger;

    public CognitoIdentityProvider(IConfiguration config, ILogger<CognitoIdentityProvider> logger)
    {
        _logger = logger;
        _userPoolId = config["Cognito:UserPoolId"] ?? throw new InvalidOperationException("Cognito:UserPoolId not configured.");
        _clientId = config["Cognito:ClientId"] ?? throw new InvalidOperationException("Cognito:ClientId not configured.");

        var region = config["AWS:Region"] ?? "us-east-1";
        var serviceUrl = config["AWS:ServiceURL"];

        var awsConfig = new AmazonCognitoIdentityProviderConfig
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(region)
        };
        if (!string.IsNullOrWhiteSpace(serviceUrl))
            awsConfig.ServiceURL = serviceUrl;

        _client = new AmazonCognitoIdentityProviderClient(awsConfig);
    }

    public async Task<RegisterResult> RegisterAsync(
        string email, string password, string name, CancellationToken ct = default)
    {
        try
        {
            var request = new SignUpRequest
            {
                ClientId = _clientId,
                Username = email,
                Password = password,
                UserAttributes =
                [
                    new AttributeType { Name = "email", Value = email },
                    new AttributeType { Name = "name", Value = name }
                ]
            };

            var response = await _client.SignUpAsync(request, ct);
            _logger.LogInformation("User {Email} registered. UserSub={Sub}", email, response.UserSub);

            return new RegisterResult(true, response.UserSub, null);
        }
        catch (UsernameExistsException)
        {
            return new RegisterResult(false, null, "An account with this email already exists.");
        }
        catch (InvalidPasswordException ex)
        {
            return new RegisterResult(false, null, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registration failed for {Email}", email);
            return new RegisterResult(false, null, "Registration failed. Please try again.");
        }
    }

    public async Task<LoginResult> LoginAsync(
        string email, string password, CancellationToken ct = default)
    {
        try
        {
            var request = new InitiateAuthRequest
            {
                AuthFlow = AuthFlowType.USER_PASSWORD_AUTH,
                ClientId = _clientId,
                AuthParameters = new Dictionary<string, string>
                {
                    ["USERNAME"] = email,
                    ["PASSWORD"] = password
                }
            };

            var response = await _client.InitiateAuthAsync(request, ct);
            var result = response.AuthenticationResult;

            _logger.LogInformation("User {Email} authenticated successfully", email);

            return new LoginResult(
                true,
                result.AccessToken,
                result.IdToken,
                result.RefreshToken,
                result.ExpiresIn,
                null);
        }
        catch (NotAuthorizedException)
        {
            return new LoginResult(false, null, null, null, null, "Incorrect email or password.");
        }
        catch (UserNotConfirmedException)
        {
            return new LoginResult(false, null, null, null, null, "Please verify your email before logging in.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed for {Email}", email);
            return new LoginResult(false, null, null, null, null, "Login failed. Please try again.");
        }
    }

    public async Task<RefreshResult> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        try
        {
            var request = new InitiateAuthRequest
            {
                AuthFlow = AuthFlowType.REFRESH_TOKEN_AUTH,
                ClientId = _clientId,
                AuthParameters = new Dictionary<string, string>
                {
                    ["REFRESH_TOKEN"] = refreshToken
                }
            };

            var response = await _client.InitiateAuthAsync(request, ct);
            var result = response.AuthenticationResult;

            return new RefreshResult(true, result.AccessToken, result.IdToken, result.ExpiresIn, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Token refresh failed");
            return new RefreshResult(false, null, null, null, "Token refresh failed.");
        }
    }
}
