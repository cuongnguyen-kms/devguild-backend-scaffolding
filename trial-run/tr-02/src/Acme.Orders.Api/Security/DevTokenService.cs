using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Acme.Orders.Api.Security;

/// <summary>Issues tokens for local use only. The signing key exists for one process run and is never stored.</summary>
internal sealed class DevTokenService
{
    private readonly SymmetricSecurityKey key = new(RandomNumberGenerator.GetBytes(32));

    public SecurityKey Key => key;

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
                [Permissions.ClaimType] = permissions.ToArray(),
            },
            NotBefore = lifetime < TimeSpan.Zero ? now.Add(lifetime).AddMinutes(-10) : now,
            Expires = now.Add(lifetime),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
