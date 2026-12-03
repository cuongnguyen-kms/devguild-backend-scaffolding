using Acme.Orders.Api;
using Acme.Orders.Api.Logging;
using Acme.Orders.Api.Secrets;
using Acme.Orders.Api.Seeding;
using Acme.Orders.Application;
using Acme.Orders.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddDeployedSecrets();
builder.AddApiLogging();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi();

var app = builder.Build();
app.LogStartup();
app.UseApi();
await app.SeedDevelopmentDataAsync();
await app.RunAsync();

public partial class Program;
