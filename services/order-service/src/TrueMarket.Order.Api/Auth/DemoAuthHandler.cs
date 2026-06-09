using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace TrueMarket.Order.Api.Auth;

public sealed class DemoAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var auth = Request.Headers.Authorization.ToString();

        if (!auth.StartsWith("Bearer demo-", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var username = auth["Bearer demo-".Length..].Trim();
        if (string.IsNullOrEmpty(username)) username = "demo";

        // Deterministic GUID so the same user always has the same buyerId
        var hash = MD5.HashData(Encoding.UTF8.GetBytes($"truemarketplace-demo-{username}"));
        var buyerId = new Guid(hash);

        var claims = new[]
        {
            new Claim("sub", buyerId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, buyerId.ToString()),
            new Claim(ClaimTypes.Name, username),
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
