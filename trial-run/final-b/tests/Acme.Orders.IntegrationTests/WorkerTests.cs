using System.Diagnostics;
using Acme.Orders.Application.Common;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests;

public sealed class WorkerTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Worker_runs_the_job_logs_the_run_and_stops_within_the_shutdown_timeout()
    {
        var job = new CountingJob();
        using var worker = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Worker:IntervalSeconds", "1");
            builder.UseSetting("Shutdown:TimeoutSeconds", "5");
            builder.ConfigureServices(services => services.AddScoped<IWorkerJob>(_ => job));
        });
        _ = worker.Server;

        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (job.Runs == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(200);
        }

        Assert.True(job.Runs >= 1, "The worker did not run the job.");
        Assert.Contains(factory.Sink.Events, e => e.MessageTemplate.Text.StartsWith("Worker run completed", StringComparison.Ordinal));

        var stopwatch = Stopwatch.StartNew();
        await worker.DisposeAsync();
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), $"Shutdown took {stopwatch.Elapsed}.");
    }

    private sealed class CountingJob : IWorkerJob
    {
        private int _runs;

        public int Runs => Volatile.Read(ref _runs);

        public Task RunAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _runs);
            return Task.CompletedTask;
        }
    }
}
