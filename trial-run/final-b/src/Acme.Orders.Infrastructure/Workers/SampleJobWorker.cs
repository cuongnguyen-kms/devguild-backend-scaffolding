using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure.Workers;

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
            Stopping(logger);
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        var correlationId = Guid.NewGuid().ToString("N");
        using var scopeLog = logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = correlationId });
        for (var attempt = 1; attempt <= settings.Value.MaxRetries; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IWorkerJob>().RunAsync(stoppingToken);
                RunCompleted(logger, attempt);
                return;
            }
#pragma warning disable CA1031 // A failing job run must not stop the worker.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                RunFailed(logger, attempt, settings.Value.MaxRetries, exception.GetType().Name);
                if (attempt < settings.Value.MaxRetries)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt), stoppingToken);
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Worker run completed on attempt {Attempt}")]
    private static partial void RunCompleted(ILogger logger, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Worker run failed on attempt {Attempt} of {MaxRetries}: {ExceptionType}")]
    private static partial void RunFailed(ILogger logger, int attempt, int maxRetries, string exceptionType);

    [LoggerMessage(Level = LogLevel.Information, Message = "Worker is stopping")]
    private static partial void Stopping(ILogger logger);
}
