namespace Acme.Orders.Api.Settings;

/// <summary>Where deployed environments read secrets from (SEC03 = AWS Secrets Manager).</summary>
public sealed class SecretsSettings
{
    public const string SectionName = "Secrets";

    /// <summary>Name of the secret that holds the application settings as JSON. Required outside Development.</summary>
    public string SecretName { get; init; } = string.Empty;

    /// <summary>Cloud region of the secret store. Required outside Development.</summary>
    public string Region { get; init; } = string.Empty;
}
