using System.ComponentModel.DataAnnotations;
using Acme.Orders.Api.Settings;
using Acme.Orders.Infrastructure.Secrets;

namespace Acme.Orders.Api;

internal static class DeployedSecrets
{
    public static IConfigurationBuilder AddDeployedSecrets(this ConfigurationManager configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);
        if (environment.IsDevelopment())
        {
            return configuration;
        }

        var secrets = configuration.GetSection(SecretsSettings.SectionName).Get<SecretsSettings>();
        if (secrets is not null && !string.IsNullOrWhiteSpace(secrets.SecretName))
        {
            Validator.ValidateObject(secrets, new ValidationContext(secrets), validateAllProperties: true);
            if (string.IsNullOrWhiteSpace(secrets.Region))
            {
                throw new InvalidOperationException("Secrets:Region is required when Secrets:SecretName is set.");
            }

            configuration.AddSecretStore(secrets.SecretName, secrets.Region);
        }

        return configuration;
    }
}
