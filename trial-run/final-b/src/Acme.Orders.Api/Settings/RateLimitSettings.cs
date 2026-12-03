using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class RateLimitSettings
{
    public const string SectionName = "RateLimit";

    [Range(1, 100000)]
    public required int Permits { get; init; }

    [Range(1, 3600)]
    public required int WindowSeconds { get; init; }
}
