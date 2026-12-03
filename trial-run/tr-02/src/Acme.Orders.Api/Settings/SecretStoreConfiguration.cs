using System.ComponentModel.DataAnnotations;
using Acme.Orders.Infrastructure.Secrets;

namespace Acme.Orders.Api.Settings;

internal static class SecretStoreConfiguration
{
    /// <summary>Adds the deployed secret store (SEC03) outside Development, when <c>Secrets:SecretName</c> is set.</summary>
    public static WebApplicationBuilder AddSecretStoreOutsideDevelopment(this WebApplicationBuilder builder)
    {
        if (builder.Environment.IsDevelopment())
        {
            return builder;
        }

        var secrets = builder.Configuration.GetSection(SecretsSettings.SectionName).Get<SecretsSettings>();
        if (secrets is null || string.IsNullOrWhiteSpace(secrets.SecretName))
        {
            return builder;
        }

        Validator.ValidateObject(secrets, new ValidationContext(secrets), validateAllProperties: true);
        if (string.IsNullOrWhiteSpace(secrets.Region))
        {
            throw new InvalidOperationException("Secrets:Region is required when Secrets:SecretName is set.");
        }

        builder.Configuration.AddSecretStore(secrets.SecretName, secrets.Region);
        return builder;
    }
}
