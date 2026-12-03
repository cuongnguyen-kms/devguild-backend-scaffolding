using Acme.Orders.Application.Common;
using Microsoft.Extensions.Logging;

namespace Acme.Orders.Infrastructure.Workers;

public sealed partial class SampleJob(ILogger<SampleJob> logger, TimeProvider timeProvider) : IWorkerJob
{
    public Task ExecuteAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var now = timeProvider.GetUtcNow();
        LogRan(logger, now);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sample job ran at {RanAt}")]
    private static partial void LogRan(ILogger logger, DateTimeOffset ranAt);
}
