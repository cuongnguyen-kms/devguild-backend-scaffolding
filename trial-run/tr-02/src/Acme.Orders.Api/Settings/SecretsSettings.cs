using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class SecretsSettings
{
    public const string SectionName = "Secrets";

    [RegularExpression("^[A-Za-z0-9/_+=.@-]{1,512}$")]
    public string? SecretName { get; init; }

    [RegularExpression("^[a-z]{2}(-[a-z]+)+-[0-9]$")]
    public string? Region { get; init; }
}
