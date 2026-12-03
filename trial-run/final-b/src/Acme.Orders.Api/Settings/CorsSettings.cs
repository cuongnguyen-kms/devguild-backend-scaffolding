using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    [Required]
    public required string[] AllowedOrigins { get; init; }
}
