using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class LimitsSettings
{
    public const string SectionName = "Limits";

    [Range(1, int.MaxValue)]
    public required int MaxBodyBytes { get; init; }

    [Range(1, 600)]
    public required int TimeoutSeconds { get; init; }
}
