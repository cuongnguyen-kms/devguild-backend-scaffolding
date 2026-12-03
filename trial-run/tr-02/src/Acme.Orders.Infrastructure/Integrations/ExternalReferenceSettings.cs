using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Infrastructure.Integrations;

public sealed class ExternalReferenceSettings
{
    public const string SectionName = "ExternalReference";

    [Required]
    [Url]
    public required string BaseUrl { get; init; }

    [Range(1, 120)]
    public required int TimeoutSeconds { get; init; }

    public string? ApiKey { get; init; }
}
