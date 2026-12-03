using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;
using Testcontainers.PostgreSql;

namespace Acme.Orders.IntegrationTests.Support;

/// <summary>Detects whether Docker runs. Integration tests that need a database are skipped when it does not.</summary>
internal static class Docker
{
    private static readonly Lazy<bool> Available = new(Probe);

    public static bool IsAvailable => Available.Value;

    private static bool Probe()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("docker", "info")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            if (process is null)
            {
                return false;
            }

            if (!process.WaitForExit(15000))
            {
                process.Kill();
                return false;
            }

            return process.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}

/// <summary>A fact that needs Docker (Testcontainers). It is skipped, never faked, when Docker does not run.</summary>
public sealed class DockerFactAttribute : FactAttribute
{
    public DockerFactAttribute()
    {
        if (!Docker.IsAvailable)
        {
            Skip = "Docker is not available: this test needs a PostgreSQL container (Testcontainers).";
        }
    }
}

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

/// <summary>Starts the real application without a database (the connection string points to a closed port).</summary>
public class PipelineFactory : WebApplicationFactory<Program>
{
    private readonly int _rateLimitPermits;
    private readonly string? _databaseConnection;

    public PipelineFactory()
        : this(100000, null)
    {
    }

    protected PipelineFactory(int rateLimitPermits, string? databaseConnection = null)
    {
        _rateLimitPermits = rateLimitPermits;
        _databaseConnection = databaseConnection;
    }
    public const string ClosedPortConnection = "Host=127.0.0.1;Port=1;Database=acme_orders;Username=app;Password=<change-me>;Timeout=1;Command Timeout=1";

    public CapturingSink Sink { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:ConnectionString"] = _databaseConnection ?? ClosedPortConnection,
            ["Seed:Enabled"] = "false",
            ["RateLimit:Permits"] = _rateLimitPermits.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Limits:MaxBodyBytes"] = "2048",
            ["Cors:AllowedOrigins:0"] = "https://app.example.com",
        }));
        builder.ConfigureServices(services => services.AddSingleton<ILogEventSink>(Sink));
        ConfigureTestServices(builder);
    }

    protected virtual void ConfigureTestServices(IWebHostBuilder builder)
    {
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(
        string subject,
        string[]? permissions = null,
        string? audience = null,
        int? expiresInSeconds = null)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/dev/token", new
        {
            subject,
            permissions = permissions ?? ["products:read", "products:write", "products:delete"],
            audience,
            expiresInSeconds,
        });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", json.RootElement.GetProperty("accessToken").GetString());
        return client;
    }
}

/// <summary>A pipeline factory with a low rate limit.</summary>
public sealed class RateLimitedFactory : PipelineFactory
{
    public RateLimitedFactory()
        : base(3)
    {
    }
}

/// <summary>Starts the real application with a PostgreSQL container from Testcontainers.</summary>
public sealed class ApiFactory() : PipelineFactory(100000, "Host=pending"), IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _db.GetConnectionString();

    public Task InitializeAsync() => _db.StartAsync();

    public new Task DisposeAsync() => _db.DisposeAsync().AsTask();

    public Task StopDatabaseAsync() => _db.StopAsync();

    protected override void ConfigureTestServices(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:ConnectionString"] = _db.GetConnectionString(),
            ["Seed:Enabled"] = "false",
        }));
    }
}
