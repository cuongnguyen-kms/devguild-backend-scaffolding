using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class AuthenticationSettings
{
    public const string SectionName = "Authentication";

    [Required]
    public required string Authority { get; init; }

    [Required]
    public required string Audience { get; init; }
}

public sealed class ShutdownSettings
{
    public const string SectionName = "Shutdown";

    [Range(1, 300)]
    public required int TimeoutSeconds { get; init; }
}

public sealed class LimitsSettings
{
    public const string SectionName = "Limits";

    [Range(1, 104_857_600)]
    public required long MaxBodyBytes { get; init; }

    [Range(1, 300)]
    public required int TimeoutSeconds { get; init; }
}

public sealed class RateLimitSettings
{
    public const string SectionName = "RateLimit";

    [Range(1, 100_000)]
    public required int Permits { get; init; }

    [Range(1, 3600)]
    public required int WindowSeconds { get; init; }
}

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    [Required]
    [MinLength(1)]
    public required string[] AllowedOrigins { get; init; }
}

public sealed class DocumentationSettings
{
    public const string SectionName = "Documentation";

    public required bool Enabled { get; init; }
}
