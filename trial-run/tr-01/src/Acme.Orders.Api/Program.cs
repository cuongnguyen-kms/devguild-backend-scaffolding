using Acme.Orders.Api;
using Acme.Orders.Api.Logging;
using Acme.Orders.Api.Settings;
using Acme.Orders.Application;
using Acme.Orders.Infrastructure;
using Acme.Orders.Infrastructure.Secrets;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Deployed environments read secrets from the secret store (SEC03). Development uses user secrets and .env.
if (!builder.Environment.IsDevelopment())
{
    var secrets = builder.Configuration.GetSection(SecretsSettings.SectionName).Get<SecretsSettings>();
    if (secrets is not null && !string.IsNullOrWhiteSpace(secrets.SecretName) && !string.IsNullOrWhiteSpace(secrets.Region))
    {
        builder.Configuration.AddSecretStore(secrets.SecretName, secrets.Region);
    }
}

builder.Host.UseSerilog(LoggingSetup.Configure);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi();

var app = builder.Build();

var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
var environmentName = app.Environment.EnvironmentName;
app.Logger.LogStarting("Acme.Orders.Api", version, environmentName);

app.UseApi();
await app.SeedDevelopmentDataAsync();
app.Run();

public partial class Program;
