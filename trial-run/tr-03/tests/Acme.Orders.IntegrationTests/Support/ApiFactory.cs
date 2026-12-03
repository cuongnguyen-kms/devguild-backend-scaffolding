using System.Net.Http.Json;
using System.Text.Json;
using Acme.Orders.Application.Products;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;
using Testcontainers.PostgreSql;

namespace Acme.Orders.IntegrationTests.Support;

public sealed class CollectingSink : ILogEventSink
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
    public CollectingSink Sink { get; } = new();

    public virtual string ConnectionString =>
        "Host=127.0.0.1;Port=1;Database=none;Username=app;Password=<change-me>;Timeout=2;Command Timeout=2";

    public IDictionary<string, string?> ExtraSettings { get; } = new Dictionary<string, string?>();

    public Type? ReplaceProductServiceWith { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ConfigureAppConfiguration((_, config) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = ConnectionString,
                ["Seed:Enabled"] = "false",
            };
            foreach (var pair in ExtraSettings)
            {
                settings[pair.Key] = pair.Value;
            }

            config.AddInMemoryCollection(settings);
        });
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<ILogEventSink>(Sink);
            if (ReplaceProductServiceWith is not null)
            {
                services.AddScoped(typeof(IProductService), ReplaceProductServiceWith);
            }
        });
    }

    public async Task<string> TokenAsync(string subject, string[]? permissions = null, int? expiresInSeconds = null, string? audience = null)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/dev/token", new { subject, permissions, audience, expiresInSeconds });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }

    public async Task<HttpClient> ClientForAsync(string subject, params string[] permissions)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", await TokenAsync(subject, permissions));
        return client;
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

    async Task IAsyncLifetime.DisposeAsync()
    {
        if (_db is not null)
        {
            await _db.DisposeAsync();
        }
    }
}
