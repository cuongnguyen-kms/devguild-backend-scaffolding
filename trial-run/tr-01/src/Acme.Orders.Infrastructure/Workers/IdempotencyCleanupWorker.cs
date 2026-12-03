using Acme.Orders.Application.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure.Workers;

/// <summary>
/// Sample background job (B01): removes expired idempotency records. Each run has its own dependency scope,
/// logs a correlation id and retries a failed run up to <see cref="WorkerSettings.MaxRetries"/> times.
/// </summary>
internal sealed partial class IdempotencyCleanupWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerSettings> settings,
    ILogger<IdempotencyCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = settings.Value;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.IntervalMinutes));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(options.MaxRetries, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            LogStopped(logger);
        }
    }

    private async Task RunOnceAsync(int maxRetries, CancellationToken cancellationToken)
    {
        var runId = Guid.NewGuid().ToString("N");
        using var logScope = logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = runId });
        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var store = scope.ServiceProvider.GetRequiredService<IIdempotencyStore>();
                var removed = await store.RemoveExpiredAsync(cancellationToken);
                LogRun(logger, removed, attempt + 1);
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogFailed(logger, exception, attempt + 1, maxRetries + 1);
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Idempotency cleanup removed {Removed} records (attempt {Attempt})")]
    private static partial void LogRun(ILogger logger, int removed, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Idempotency cleanup failed (attempt {Attempt} of {Total})")]
    private static partial void LogFailed(ILogger logger, Exception exception, int attempt, int total);

    [LoggerMessage(Level = LogLevel.Information, Message = "Idempotency cleanup worker stopped")]
    private static partial void LogStopped(ILogger logger);
}
