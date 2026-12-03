using Acme.Orders.Api;
using Acme.Orders.Api.Logging;
using Acme.Orders.Api.Settings;
using Acme.Orders.Application;
using Acme.Orders.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddSecretStoreOutsideDevelopment();
builder.Host.UseApiLogging();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi();

var app = builder.Build();
app.UseApi();

var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
var environmentName = app.Environment.EnvironmentName;
app.Logger.Starting("Acme.Orders.Api", version, environmentName);

await app.SeedDevelopmentDataAsync();
await app.RunAsync();

public partial class Program;
