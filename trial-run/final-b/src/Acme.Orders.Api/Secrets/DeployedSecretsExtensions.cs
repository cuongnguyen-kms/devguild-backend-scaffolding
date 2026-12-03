using System.ComponentModel.DataAnnotations;
using Acme.Orders.Api.Settings;
using Acme.Orders.Infrastructure.Secrets;

namespace Acme.Orders.Api.Secrets;

public static class DeployedSecretsExtensions
{
    public static WebApplicationBuilder AddDeployedSecrets(this WebApplicationBuilder builder)
    {
        if (builder.Environment.IsDevelopment())
        {
            return builder;
        }

        var secrets = builder.Configuration.GetSection(SecretsSettings.SectionName).Get<SecretsSettings>();
        if (secrets is not null && !string.IsNullOrWhiteSpace(secrets.SecretName))
        {
            Validator.ValidateObject(secrets, new ValidationContext(secrets), validateAllProperties: true);
            if (string.IsNullOrWhiteSpace(secrets.Region))
            {
                throw new InvalidOperationException("Secrets:Region is required when Secrets:SecretName is set.");
            }

            builder.Configuration.AddSecretStore(secrets.SecretName, secrets.Region);
        }

        return builder;
    }
}
