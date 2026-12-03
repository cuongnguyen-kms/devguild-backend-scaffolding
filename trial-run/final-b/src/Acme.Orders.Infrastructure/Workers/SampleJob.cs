using Acme.Orders.Application.Common;
using Microsoft.Extensions.Logging;

namespace Acme.Orders.Infrastructure.Workers;

internal sealed partial class SampleJob(IIdempotencyStore store, ILogger<SampleJob> logger) : IWorkerJob
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var removed = await store.DeleteExpiredAsync(cancellationToken);
        Purged(logger, removed);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sample job removed {Removed} expired idempotency records")]
    private static partial void Purged(ILogger logger, int removed);
}
