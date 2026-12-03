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
