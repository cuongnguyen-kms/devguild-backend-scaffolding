using System.ComponentModel.DataAnnotations;
using Acme.Orders.Infrastructure.Idempotency;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure.Workers;

public sealed class WorkerSettings
{
    public const string SectionName = "Worker";

    [Range(1, 86400)]
    public required int IntervalSeconds { get; init; }

    [Range(1, 10)]
    public required int MaxAttempts { get; init; }
}

internal sealed partial class CleanupWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    IOptions<WorkerSettings> settings,
    ILogger<CleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.Value.IntervalSeconds), timeProvider);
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

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        var runId = Guid.NewGuid().ToString("N");
        using (logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = runId }))
        {
            for (var attempt = 1; attempt <= settings.Value.MaxAttempts; attempt++)
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var now = timeProvider.GetUtcNow();
                    var removed = await db.Set<IdempotencyRecord>()
                        .Where(r => r.ExpiresAt < now)
                        .ExecuteDeleteAsync(stoppingToken);
                    LogRun(logger, removed, attempt);
                    return;
                }
#pragma warning disable CA1031 // A failed run is retried and logged, and must not stop the host.
                catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
                {
                    LogFailed(logger, attempt, exception.GetType().Name);
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleanup worker run finished: removed {Removed} expired idempotency records on attempt {Attempt}")]
    private static partial void LogRun(ILogger logger, int removed, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cleanup worker attempt {Attempt} failed with {ExceptionType}")]
    private static partial void LogFailed(ILogger logger, int attempt, string exceptionType);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleanup worker is stopping")]
    private static partial void LogStopping(ILogger logger);
}
