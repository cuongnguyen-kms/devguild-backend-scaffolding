using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.Infrastructure.Idempotency;
using Acme.Orders.Infrastructure.Integrations;
using Acme.Orders.Infrastructure.Persistence;
using Acme.Orders.Infrastructure.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<DatabaseSettings>()
            .BindConfiguration(DatabaseSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<WorkerSettings>()
            .BindConfiguration(WorkerSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<ExternalReferenceSettings>()
            .BindConfiguration(ExternalReferenceSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var db = sp.GetRequiredService<IOptions<DatabaseSettings>>().Value;
            switch (db.Provider)
            {
                case "PostgreSQL":
                    options.UseNpgsql(db.ConnectionString, o => o.CommandTimeout(db.CommandTimeoutSeconds));
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported database provider '{db.Provider}'.");
            }
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IDataSeeder, DevelopmentDataSeeder>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();

        services.AddHealthChecks()
            .AddNpgSql(
                sp => sp.GetRequiredService<IOptions<DatabaseSettings>>().Value.ConnectionString,
                name: "database",
                tags: ["ready"]);

        services.AddHostedService<IdempotencyCleanupWorker>();

        services.AddHttpClient<IExternalReferenceClient, ExternalReferenceClient>((sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<ExternalReferenceSettings>>().Value;
                client.BaseAddress = new Uri(settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + "/");
                if (!string.IsNullOrWhiteSpace(settings.ApiKey))
                {
                    client.DefaultRequestHeaders.Add("X-Api-Key", settings.ApiKey);
                }
            })
            .AddStandardResilienceHandler();

        return services;
    }
}
