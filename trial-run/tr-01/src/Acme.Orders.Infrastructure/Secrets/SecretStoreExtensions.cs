using Kralizek.Extensions.Configuration;
using Microsoft.Extensions.Configuration;

namespace Acme.Orders.Infrastructure.Secrets;

public static class SecretStoreExtensions
{
    /// <summary>
    /// Adds AWS Secrets Manager (SEC03) as a configuration source. Only the secret named <paramref name="secretName"/> is read.
    /// The secret holds a JSON object whose keys are configuration keys, for example "Database:ConnectionString".
    /// Cloud SDK types stay in Infrastructure (INT-08). The caller needs only the secretsmanager:GetSecretValue permission.
    /// </summary>
    public static IConfigurationBuilder AddSecretStore(this IConfigurationBuilder builder, string secretName, string region)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(secretName);
        ArgumentException.ThrowIfNullOrWhiteSpace(region);

        // The AWS SDK reads the region from AWS_REGION. An explicit value in the environment wins.
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AWS_REGION")))
        {
            Environment.SetEnvironmentVariable("AWS_REGION", region);
        }

        return builder.AddSecretsManagerKnownSecret(secretName);
    }
}
