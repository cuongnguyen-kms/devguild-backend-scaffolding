using System.ComponentModel.DataAnnotations;
using Acme.Orders.Api;
using Acme.Orders.Api.Http;
using Acme.Orders.Api.Logging;
using Acme.Orders.Api.Settings;
using Acme.Orders.Application;
using Acme.Orders.Infrastructure;
using Acme.Orders.Infrastructure.Secrets;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Display;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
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
}

builder.Host.UseSerilog((ctx, services, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .ReadFrom.Services(services)
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("System", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.With(new RequestContextEnricher(services.GetService<IHttpContextAccessor>()))
    .Enrich.WithProperty("environment", ctx.HostingEnvironment.EnvironmentName)
    .Enrich.WithProperty("version", typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown")
    .Destructure.With<SensitiveDataDestructuringPolicy>()
    .WriteTo.Console(ctx.HostingEnvironment.IsDevelopment()
        ? new MessageTemplateTextFormatter("{Timestamp:HH:mm:ss} {Level:u3} {Message:lj}{NewLine}{Exception}")
        : new JsonLogFormatter()));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi();

var app = builder.Build();

var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
var environmentName = app.Environment.EnvironmentName;
app.Logger.Starting("Acme.Orders.Api", version, environmentName);

app.UseApi();
await app.SeedDevelopmentDataAsync();
await app.RunAsync();

public partial class Program;
