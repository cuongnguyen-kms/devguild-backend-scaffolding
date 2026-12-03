using Acme.Orders.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;
using Testcontainers.PostgreSql;

namespace Acme.Orders.IntegrationTests.Support;

public sealed class CapturingSink : ILogEventSink
{
    private readonly List<LogEvent> _events = [];

    public IReadOnlyList<LogEvent> Events
    {
        get
        {
            lock (_events)
            {
                return [.. _events];
            }
        }
    }

    public void Emit(LogEvent logEvent)
    {
        lock (_events)
        {
            _events.Add(logEvent);
        }
    }
}

public class ApiFactory : WebApplicationFactory<Program>
{
    public CapturingSink Sink { get; } = new();

    public virtual string ConnectionString =>
        "Host=127.0.0.1;Port=1;Database=none;Username=app;Password=<change-me>;Timeout=2;Command Timeout=2";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseSetting("Database:ConnectionString", ConnectionString);
        builder.UseSetting("Seed:Enabled", "false");
        builder.ConfigureServices(services => services.AddSingleton<ILogEventSink>(Sink));
    }
}

public sealed class LowRateLimitApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.ConfigureWebHost(builder);
        builder.UseSetting("RateLimit:Permits", "2");
        builder.UseSetting("RateLimit:WindowSeconds", "60");
    }
}

public sealed class PostgresApiFactory : ApiFactory, IAsyncLifetime
{
    private readonly PostgreSqlContainer? _db = Docker.IsAvailable ? new PostgreSqlBuilder("postgres:17").Build() : null;

    public override string ConnectionString => _db?.GetConnectionString() ?? base.ConnectionString;

    public async Task InitializeAsync()
    {
        if (_db is null)
        {
            return;
        }

        await _db.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        if (_db is not null)
        {
            await _db.DisposeAsync();
        }
    }
}
