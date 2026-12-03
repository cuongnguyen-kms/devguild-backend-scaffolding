using Kralizek.Extensions.Configuration;
using Microsoft.Extensions.Configuration;

namespace Acme.Orders.Infrastructure.Secrets;

public static class SecretStoreExtensions
{
    public static IConfigurationBuilder AddSecretStore(this IConfigurationBuilder builder, string secretName, string region)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(secretName);
        ArgumentException.ThrowIfNullOrWhiteSpace(region);
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AWS_REGION")))
        {
            Environment.SetEnvironmentVariable("AWS_REGION", region);
        }

        return builder.AddSecretsManagerKnownSecret(secretName);
    }
}
