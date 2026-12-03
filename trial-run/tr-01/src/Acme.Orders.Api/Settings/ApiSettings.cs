using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class AuthenticationSettings
{
    public const string SectionName = "Authentication";

    /// <summary>Token issuer / OIDC authority. Production sets the concrete provider (I01).</summary>
    [Required]
    public string Authority { get; init; } = string.Empty;

    /// <summary>Expected token audience.</summary>
    [Required]
    public string Audience { get; init; } = string.Empty;
}

public sealed class RateLimitSettings
{
    public const string SectionName = "RateLimit";

    [Range(1, 100000)]
    public int Permits { get; init; }

    [Range(1, 3600)]
    public int WindowSeconds { get; init; }
}

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    /// <summary>Explicit list of allowed origins. Never "any origin" together with credentials.</summary>
    public string[] AllowedOrigins { get; init; } = [];
}

public sealed class LimitsSettings
{
    public const string SectionName = "Limits";

    [Range(1, 104857600)]
    public long MaxBodyBytes { get; init; }

    [Range(1, 600)]
    public int TimeoutSeconds { get; init; }
}

public sealed class DocumentationSettings
{
    public const string SectionName = "Documentation";

    /// <summary>Documentation page on or off. Always on in Development, off in Production unless approved.</summary>
    public bool Enabled { get; init; }
}

public sealed class DeprecationSettings
{
    public const string SectionName = "Deprecation";

    /// <summary>Sunset date (HTTP date text) sent with a deprecated API version. Empty when no version is deprecated.</summary>
    public string? Sunset { get; init; }
}
