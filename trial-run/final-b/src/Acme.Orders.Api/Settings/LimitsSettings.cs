using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class LimitsSettings
{
    public const string SectionName = "Limits";

    [Range(1, 104857600)]
    public required long MaxBodyBytes { get; init; }

    [Range(1, 600)]
    public required int TimeoutSeconds { get; init; }
}
