using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Api.Settings;

public sealed class SecretsSettings
{
    public const string SectionName = "Secrets";

    [RegularExpression("^[A-Za-z0-9/_+=.@-]{1,512}$", ErrorMessage = "Secrets:SecretName has characters that a secret name cannot hold.")]
    public string? SecretName { get; init; }

    [RegularExpression("^[a-z]{2}(-[a-z]+)+-[0-9]$", ErrorMessage = "Secrets:Region must look like eu-west-1.")]
    public string? Region { get; init; }
}
