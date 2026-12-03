using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure.Workers;

public sealed partial class SampleJobWorker(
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
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            LogStopping(logger);
        }
    }

    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        var correlationId = Guid.NewGuid().ToString("N");
        var maxRetries = settings.Value.MaxRetries;
        using var scopeLog = logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = correlationId });
        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                var scope = scopeFactory.CreateAsyncScope();
                await using (scope)
                {
                    await scope.ServiceProvider.GetRequiredService<IWorkerJob>().ExecuteAsync(cancellationToken);
                }

                LogRun(logger, attempt);
                return;
            }
#pragma warning disable CA1031 // A failing job attempt is logged and retried, never allowed to stop the worker.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                LogAttemptFailed(logger, exception, attempt, maxRetries);
            }
        }

        LogGaveUp(logger, maxRetries);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Worker run finished on attempt {Attempt}")]
    private static partial void LogRun(ILogger logger, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Worker run failed on attempt {Attempt} of {MaxRetries}")]
    private static partial void LogAttemptFailed(ILogger logger, Exception exception, int attempt, int maxRetries);

    [LoggerMessage(Level = LogLevel.Error, Message = "Worker run gave up after {MaxRetries} attempts")]
    private static partial void LogGaveUp(ILogger logger, int maxRetries);

    [LoggerMessage(Level = LogLevel.Information, Message = "Worker is stopping")]
    private static partial void LogStopping(ILogger logger);
}
