using System.Security.Cryptography;
using Acme.Orders.Application.Common;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Acme.Orders.Api.Security;

/// <summary>Permissions, in one place. One authorization policy exists per permission.</summary>
public static class Permissions
{
    public const string ClaimType = "permission";
    public const string ProductsRead = "products:read";
    public const string ProductsWrite = "products:write";
    public const string ProductsDelete = "products:delete";

    public static readonly IReadOnlyList<string> All = [ProductsRead, ProductsWrite, ProductsDelete];
}

/// <summary>Issues tokens for local use. Mapped and trusted only in Development.</summary>
internal sealed class DevTokenService
{
    private readonly SymmetricSecurityKey _key = new(RandomNumberGenerator.GetBytes(32));

    public SecurityKey Key => _key;

    public string Issue(string issuer, string audience, string subject, IEnumerable<string> permissions, TimeSpan lifetime)
    {
        ArgumentNullException.ThrowIfNull(permissions);
        var now = DateTime.UtcNow;
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = subject,
            [Permissions.ClaimType] = permissions.ToArray(),
        };
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = claims,
            NotBefore = lifetime < TimeSpan.Zero ? now.Add(lifetime).AddMinutes(-10) : now,
            Expires = now.Add(lifetime),
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256),
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}

internal sealed record DevTokenRequest(string Subject, string[]? Permissions, string? Audience, int? ExpiresInSeconds);

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string Id => accessor.HttpContext?.User.FindFirst("sub")?.Value ?? "system";
}

internal sealed class HttpCorrelationContext(IHttpContextAccessor accessor) : ICorrelationContext
{
    public string? CorrelationId =>
        accessor.HttpContext?.Items[Middleware.CorrelationMiddleware.Header] as string;
}
