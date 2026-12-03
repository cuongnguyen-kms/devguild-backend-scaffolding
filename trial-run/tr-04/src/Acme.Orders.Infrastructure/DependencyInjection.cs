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
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton(TimeProvider.System);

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

        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IDataSeeder, DevelopmentDataSeeder>();
        services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();

        services.AddScoped<IWorkerJob, SampleJob>();
        services.AddHostedService<SampleJobWorker>();

        services.AddTransient<CorrelationForwardingHandler>();
        services.AddHttpClient<IExternalReferenceClient, ExternalReferenceClient>((sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<ExternalReferenceSettings>>().Value;
            client.BaseAddress = new Uri(settings.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
        })
            .AddHttpMessageHandler<CorrelationForwardingHandler>()
            .AddStandardResilienceHandler();

        return services;
    }
}
