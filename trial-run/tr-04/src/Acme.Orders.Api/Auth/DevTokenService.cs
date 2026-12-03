using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Acme.Orders.Api.Auth;

internal sealed class DevTokenService
{
    private readonly SymmetricSecurityKey _key = new(RandomNumberGenerator.GetBytes(32));

    public SecurityKey Key => _key;

    public string Issue(string issuer, string audience, string subject, IEnumerable<string> permissions, TimeSpan lifetime)
    {
        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = subject,
                ["permission"] = permissions.ToArray(),
            },
            NotBefore = lifetime < TimeSpan.Zero ? now.Add(lifetime).AddMinutes(-10) : now,
            Expires = now.Add(lifetime),
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256),
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}

internal sealed record DevTokenRequest(string Subject, string[]? Permissions, string? Audience, int? ExpiresInSeconds);
