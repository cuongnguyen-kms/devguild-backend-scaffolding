using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Idempotency;

internal sealed class IdempotencyStore(AppDbContext db, TimeProvider timeProvider) : IIdempotencyStore
{
    private static readonly TimeSpan Retention = TimeSpan.FromHours(24);

    public async Task<IdempotencyResult> BeginAsync(string key, string requestHash, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await db.IdempotencyRecords
            .Where(r => r.Key == key && r.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

        db.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Key = key,
            RequestHash = requestHash,
            State = IdempotencyRecord.InProgress,
            CreatedAt = now,
            ExpiresAt = now.Add(Retention),
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new IdempotencyResult(IdempotencyOutcome.Started, null);
        }
        catch (ConflictException)
        {
            db.ChangeTracker.Clear();
        }

        var existing = await db.IdempotencyRecords.AsNoTracking().SingleAsync(r => r.Key == key, cancellationToken);
        if (existing.RequestHash != requestHash)
        {
            return new IdempotencyResult(IdempotencyOutcome.Mismatch, null);
        }

        if (existing.State == IdempotencyRecord.InProgress)
        {
            return new IdempotencyResult(IdempotencyOutcome.InProgress, null);
        }

        var stored = new StoredResponse(existing.ResponseStatus ?? 200, existing.ResponseLocation, existing.ResponseBody ?? "null");
        return new IdempotencyResult(IdempotencyOutcome.Replay, stored);
    }

    public Task CompleteAsync(string key, StoredResponse response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);
        return db.IdempotencyRecords
            .Where(r => r.Key == key)
            .ExecuteUpdateAsync(
                s => s.SetProperty(r => r.State, IdempotencyRecord.Completed)
                    .SetProperty(r => r.ResponseStatus, response.StatusCode)
                    .SetProperty(r => r.ResponseLocation, response.Location)
                    .SetProperty(r => r.ResponseBody, response.Body),
                cancellationToken);
    }

    public Task AbandonAsync(string key, CancellationToken cancellationToken) =>
        db.IdempotencyRecords.Where(r => r.Key == key).ExecuteDeleteAsync(cancellationToken);

    public Task<int> RemoveExpiredAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        return db.IdempotencyRecords.Where(r => r.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
    }
}
