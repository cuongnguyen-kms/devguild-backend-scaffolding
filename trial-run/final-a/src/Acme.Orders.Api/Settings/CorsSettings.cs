using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    [Required]
    [MinLength(1)]
    public required string[] AllowedOrigins { get; init; }
}
