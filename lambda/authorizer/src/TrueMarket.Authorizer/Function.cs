using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace TrueMarket.Authorizer;

/// <summary>
/// AWS API Gateway Lambda Authorizer.
/// Validates Cognito JWTs and returns IAM allow/deny policy documents.
/// Caches the Cognito JWKS in memory with TTL.
/// </summary>
public sealed class Function
{
    private static readonly HttpClient HttpClient = new();
    private static JsonWebKeySet? _cachedJwks;
    private static DateTime _jwksCachedAt = DateTime.MinValue;
    private static readonly TimeSpan JwksCacheTtl = TimeSpan.FromHours(1);

    private readonly string _userPoolId;
    private readonly string _region;
    private readonly string _audience;

    public Function()
    {
        _userPoolId = Environment.GetEnvironmentVariable("COGNITO_USER_POOL_ID")
            ?? throw new InvalidOperationException("COGNITO_USER_POOL_ID not set.");
        _region = Environment.GetEnvironmentVariable("AWS_REGION") ?? "us-east-1";
        _audience = Environment.GetEnvironmentVariable("COGNITO_CLIENT_ID")
            ?? throw new InvalidOperationException("COGNITO_CLIENT_ID not set.");
    }

    public async Task<APIGatewayCustomAuthorizerResponse> FunctionHandler(
        APIGatewayCustomAuthorizerRequest request,
        ILambdaContext context)
    {
        var token = ExtractBearerToken(request.AuthorizationToken);

        if (string.IsNullOrWhiteSpace(token))
        {
            context.Logger.LogWarning("No bearer token found in Authorization header.");
            return DenyPolicy("user", request.MethodArn);
        }

        try
        {
            var principal = await ValidateTokenAsync(token);
            var userId = principal.FindFirst("sub")?.Value ?? "unknown";
            var email = principal.FindFirst("email")?.Value ?? "";

            context.Logger.LogInformation("Authorized user {UserId}", userId);

            return AllowPolicy(userId, request.MethodArn, new Dictionary<string, object>
            {
                ["userId"] = userId,
                ["email"] = email
            });
        }
        catch (SecurityTokenExpiredException)
        {
            context.Logger.LogWarning("Token has expired.");
            return DenyPolicy("expired", request.MethodArn);
        }
        catch (SecurityTokenException ex)
        {
            context.Logger.LogWarning("Invalid token: {Message}", ex.Message);
            return DenyPolicy("invalid", request.MethodArn);
        }
        catch (Exception ex)
        {
            context.Logger.LogError("Authorizer error: {Message}", ex.Message);
            return DenyPolicy("error", request.MethodArn);
        }
    }

    private async Task<System.Security.Claims.ClaimsPrincipal> ValidateTokenAsync(string token)
    {
        var jwks = await GetJwksAsync();

        var issuer = $"https://cognito-idp.{_region}.amazonaws.com/{_userPoolId}";

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = jwks.Keys,
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = _audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        var handler = new JwtSecurityTokenHandler();
        return handler.ValidateToken(token, validationParameters, out _);
    }

    private async Task<JsonWebKeySet> GetJwksAsync()
    {
        if (_cachedJwks is not null && DateTime.UtcNow - _jwksCachedAt < JwksCacheTtl)
            return _cachedJwks;

        var jwksUrl = $"https://cognito-idp.{_region}.amazonaws.com/{_userPoolId}/.well-known/jwks.json";
        var json = await HttpClient.GetStringAsync(jwksUrl);

        _cachedJwks = new JsonWebKeySet(json);
        _jwksCachedAt = DateTime.UtcNow;

        return _cachedJwks;
    }

    private static string ExtractBearerToken(string? authorizationHeader)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
            return string.Empty;

        if (authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return authorizationHeader["Bearer ".Length..].Trim();

        return authorizationHeader.Trim();
    }

    private static APIGatewayCustomAuthorizerResponse AllowPolicy(
        string principalId,
        string methodArn,
        Dictionary<string, object>? context = null)
    {
        // Convert the specific method ARN to a wildcard to allow all methods in the same stage/API
        var arnParts = methodArn.Split(':');
        var region = arnParts.Length > 3 ? arnParts[3] : "*";
        var accountId = arnParts.Length > 4 ? arnParts[4] : "*";
        var apiParts = arnParts.Length > 5 ? arnParts[5].Split('/') : [];
        var apiId = apiParts.Length > 0 ? apiParts[0] : "*";
        var stage = apiParts.Length > 1 ? apiParts[1] : "*";
        var wildcardArn = $"arn:aws:execute-api:{region}:{accountId}:{apiId}/{stage}/*/*";

        return new APIGatewayCustomAuthorizerResponse
        {
            PrincipalID = principalId,
            PolicyDocument = new APIGatewayCustomAuthorizerPolicy
            {
                Version = "2012-10-17",
                Statement =
                [
                    new APIGatewayCustomAuthorizerPolicy.IAMPolicyStatement
                    {
                        Effect = "Allow",
                        Action = ["execute-api:Invoke"],
                        Resource = [wildcardArn]
                    }
                ]
            },
            Context = context
        };
    }

    private static APIGatewayCustomAuthorizerResponse DenyPolicy(string principalId, string methodArn)
    {
        return new APIGatewayCustomAuthorizerResponse
        {
            PrincipalID = principalId,
            PolicyDocument = new APIGatewayCustomAuthorizerPolicy
            {
                Version = "2012-10-17",
                Statement =
                [
                    new APIGatewayCustomAuthorizerPolicy.IAMPolicyStatement
                    {
                        Effect = "Deny",
                        Action = ["execute-api:Invoke"],
                        Resource = [methodArn]
                    }
                ]
            }
        };
    }
}
