using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Infrastructure.Settings;

public sealed class ExternalReferenceSettings
{
    public const string SectionName = "ExternalReference";

    [Required]
    [Url]
    public required string BaseUrl { get; init; }

    [Range(1, 60)]
    public required int TimeoutSeconds { get; init; }

    [Range(1, 5)]
    public required int RetryCount { get; init; }
}
