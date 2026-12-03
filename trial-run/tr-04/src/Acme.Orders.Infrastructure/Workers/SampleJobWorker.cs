using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure.Workers;

internal sealed partial class SampleJob(ILogger<SampleJob> logger) : IWorkerJob
{
    public Task RunAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        LogRan(logger);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sample background job ran")]
    private static partial void LogRan(ILogger logger);
}

internal sealed partial class SampleJobWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerSettings> settings,
    ILogger<SampleJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.Value.IntervalSeconds));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= settings.Value.MaxRetries + 1; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var correlationId = Guid.NewGuid().ToString("N");
                using (logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = correlationId }))
                {
                    await scope.ServiceProvider.GetRequiredService<IWorkerJob>().RunAsync(stoppingToken);
                }

                return;
            }
#pragma warning disable CA1031 // A failed job run must not stop the worker.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                LogJobFailed(logger, attempt, exception.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sample job attempt {Attempt} failed with {ExceptionType}")]
    private static partial void LogJobFailed(ILogger logger, int attempt, string exceptionType);
}
