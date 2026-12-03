using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Settings;
using Acme.Orders.Infrastructure.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Acme.Orders.IntegrationTests;

public class WorkerTests
{
    [Fact]
    public async Task Worker_runs_the_job_and_stops_within_the_timeout_on_shutdown()
    {
        var job = new CountingJob(failures: 0);
        using var worker = CreateWorker(job, intervalSeconds: 1, maxRetries: 3);

        await worker.StartAsync(CancellationToken.None);
        await WaitUntilAsync(() => job.Calls >= 1, TimeSpan.FromSeconds(10));
        using var shutdown = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await worker.StopAsync(shutdown.Token);

        Assert.True(job.Calls >= 1);
        Assert.True(worker.ExecuteTask?.IsCompleted);
    }

    [Fact]
    public async Task Run_retries_a_failing_job_until_it_succeeds()
    {
        var job = new CountingJob(failures: 2);
        using var worker = CreateWorker(job, intervalSeconds: 3600, maxRetries: 3);

        await worker.RunOnceAsync(CancellationToken.None);

        Assert.Equal(3, job.Calls);
        Assert.Equal(1, job.Successes);
    }

    [Fact]
    public async Task Run_gives_up_after_the_retry_limit()
    {
        var job = new CountingJob(failures: 100);
        using var worker = CreateWorker(job, intervalSeconds: 3600, maxRetries: 3);

        await worker.RunOnceAsync(CancellationToken.None);

        Assert.Equal(3, job.Calls);
        Assert.Equal(0, job.Successes);
    }

    private static SampleJobWorker CreateWorker(CountingJob job, int intervalSeconds, int maxRetries)
    {
        var provider = new ServiceCollection().AddScoped<IWorkerJob>(_ => job).BuildServiceProvider();
        return new SampleJobWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new WorkerSettings { IntervalSeconds = intervalSeconds, MaxRetries = maxRetries }),
            NullLogger<SampleJobWorker>.Instance);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
        }
    }

    private sealed class CountingJob(int failures) : IWorkerJob
    {
        private int _calls;
        private int _successes;

        public int Calls => Volatile.Read(ref _calls);

        public int Successes => Volatile.Read(ref _successes);

        public Task ExecuteAsync(CancellationToken cancellationToken)
        {
            var call = Interlocked.Increment(ref _calls);
            if (call <= failures)
            {
                throw new InvalidOperationException("The job failed on purpose.");
            }

            Interlocked.Increment(ref _successes);
            return Task.CompletedTask;
        }
    }
}
