using System.Diagnostics;
using Acme.Orders.Infrastructure.Integrations;
using Acme.Orders.IntegrationTests.Infrastructure;
using Acme.Orders.IntegrationTests.Pipeline;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acme.Orders.IntegrationTests.Integrations;

/// <summary>INT-01: the sample worker logs its runs, stops retrying at the limit and stops with the application.</summary>
public sealed class WorkerTests
{
    [Fact]
    public async Task Worker_run_stops_retrying_at_the_attempt_limit_when_the_database_is_down()
    {
        await using var factory = new ApiFactory();
        _ = factory.CreateClient();
        var logger = new CapturingLogger<IdempotencyCleanupWorker>();
        var settings = Options.Create(new WorkerSettings { IntervalSeconds = 1, MaxAttempts = 3 });
        var worker = new IdempotencyCleanupWorker(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            settings,
            TimeProvider.System,
            logger);

        await worker.RunOnceAsync(CancellationToken.None);

        Assert.Equal(3, logger.Entries.Count(e => e.Level == LogLevel.Warning));
        Assert.Contains(logger.Scopes, s => s is Dictionary<string, object> d && d.ContainsKey("correlationId"));
    }

    [Fact]
    public async Task Application_stops_within_the_shutdown_timeout_while_the_worker_runs()
    {
        var factory = new ApiFactory().WithWebHostBuilder(b =>
        {
            b.UseSetting("Worker:IntervalSeconds", "1");
            b.UseSetting("Shutdown:TimeoutSeconds", "5");
        });
        _ = factory.CreateClient();
        await Task.Delay(TimeSpan.FromSeconds(2.5));

        var watch = Stopwatch.StartNew();
        await factory.DisposeAsync();
        watch.Stop();

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"Shutdown took {watch.Elapsed}");
    }
}
