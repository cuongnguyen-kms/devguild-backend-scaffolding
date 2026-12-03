using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure.Integrations;

/// <summary>Sample background job (INT-01): removes expired idempotency records.</summary>
internal sealed partial class IdempotencyCleanupWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerSettings> settings,
    TimeProvider timeProvider,
    ILogger<IdempotencyCleanupWorker> logger) : BackgroundService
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

    internal async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        var runId = Guid.NewGuid().ToString("N");
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = runId });
        for (var attempt = 1; attempt <= settings.Value.MaxAttempts; attempt++)
        {
            try
            {
                await using var serviceScope = scopeFactory.CreateAsyncScope();
                var db = serviceScope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = timeProvider.GetUtcNow();
                var removed = await db.IdempotencyRecords.Where(r => r.ExpiresAt < now).ExecuteDeleteAsync(cancellationToken);
                LogRun(logger, removed);
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRunFailed(logger, attempt, settings.Value.MaxAttempts, exception.GetType().Name);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Idempotency cleanup removed {Removed} expired records")]
    private static partial void LogRun(ILogger logger, int removed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Idempotency cleanup attempt {Attempt} of {MaxAttempts} failed with {ExceptionType}")]
    private static partial void LogRunFailed(ILogger logger, int attempt, int maxAttempts, string exceptionType);
}
