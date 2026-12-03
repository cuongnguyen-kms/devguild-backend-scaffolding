using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.Infrastructure.ExternalReference;
using Acme.Orders.Infrastructure.Idempotency;
using Acme.Orders.Infrastructure.Persistence;
using Acme.Orders.Infrastructure.Products;
using Acme.Orders.Infrastructure.Seeding;
using Acme.Orders.Infrastructure.Settings;
using Acme.Orders.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        AddSettings(services);
        AddPersistence(services);
        AddWorker(services);
        AddExternalReference(services);
        return services;
    }

    private static void AddSettings(IServiceCollection services)
    {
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
    }

    private static void AddPersistence(IServiceCollection services)
    {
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

        services.AddHealthChecks()
            .AddNpgSql(
                sp => sp.GetRequiredService<IOptions<DatabaseSettings>>().Value.ConnectionString,
                name: "database",
                tags: ["ready"]);

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
        services.AddScoped<IDataSeeder, DevelopmentDataSeeder>();
    }

    private static void AddWorker(IServiceCollection services)
    {
        services.AddScoped<IWorkerJob, SampleJob>();
        services.AddHostedService<SampleJobWorker>();
    }

    private static void AddExternalReference(IServiceCollection services)
    {
        services.AddTransient<CorrelationForwardingHandler>();
        services.AddHttpClient<IExternalReferenceClient, ExternalReferenceClient>((sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<ExternalReferenceSettings>>().Value;
                client.BaseAddress = new Uri(settings.BaseUrl);
                if (!string.IsNullOrWhiteSpace(settings.ApiKey))
                {
                    client.DefaultRequestHeaders.Add("X-Api-Key", settings.ApiKey);
                }
            })
            .AddHttpMessageHandler<CorrelationForwardingHandler>()
            .AddStandardResilienceHandler()
            .Configure((options, sp) =>
            {
                var timeout = TimeSpan.FromSeconds(sp.GetRequiredService<IOptions<ExternalReferenceSettings>>().Value.TimeoutSeconds);
                options.AttemptTimeout.Timeout = timeout;
                options.TotalRequestTimeout.Timeout = timeout * 4;
                options.CircuitBreaker.SamplingDuration = timeout * 4;
                options.Retry.DisableForUnsafeHttpMethods();
            });
    }
}
