using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Idempotency;

internal sealed class IdempotencyStore(AppDbContext db, TimeProvider timeProvider) : IIdempotencyStore
{
    public static readonly TimeSpan Retention = TimeSpan.FromHours(24);

    public async Task<IdempotencyBeginResult> BeginAsync(string key, string requestHash, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await db.IdempotencyRecords
            .Where(r => r.Key == key && r.ExpiresAt < now)
            .ExecuteDeleteAsync(cancellationToken);

        var record = new IdempotencyRecord
        {
            Key = key,
            RequestHash = requestHash,
            State = IdempotencyState.InProgress,
            CreatedAt = now,
            ExpiresAt = now.Add(Retention),
        };
        await db.IdempotencyRecords.AddAsync(record, cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new IdempotencyBeginResult(IdempotencyOutcome.Started, null);
        }
        catch (ConflictException)
        {
            db.Entry(record).State = EntityState.Detached;
        }

        var existing = await db.IdempotencyRecords.AsNoTracking().FirstOrDefaultAsync(r => r.Key == key, cancellationToken);
        if (existing is null)
        {
            // The other request failed and deleted its record between our insert and our read.
            return new IdempotencyBeginResult(IdempotencyOutcome.InProgress, null);
        }

        if (existing.RequestHash != requestHash)
        {
            return new IdempotencyBeginResult(IdempotencyOutcome.HashMismatch, null);
        }

        if (existing.State == IdempotencyState.InProgress)
        {
            return new IdempotencyBeginResult(IdempotencyOutcome.InProgress, null);
        }

        var headers = JsonSerializer.Deserialize<Dictionary<string, string>>(existing.HeadersJson ?? "{}") ?? [];
        return new IdempotencyBeginResult(
            IdempotencyOutcome.Replay,
            new StoredResponse(existing.StatusCode ?? 200, headers, existing.Body ?? []));
    }

    public async Task CompleteAsync(string key, StoredResponse response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);
        var headersJson = JsonSerializer.Serialize(response.Headers);
        await db.IdempotencyRecords
            .Where(r => r.Key == key)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(r => r.State, IdempotencyState.Completed)
                    .SetProperty(r => r.StatusCode, response.StatusCode)
                    .SetProperty(r => r.HeadersJson, headersJson)
                    .SetProperty(r => r.Body, response.Body),
                cancellationToken);
    }

    public async Task AbandonAsync(string key, CancellationToken cancellationToken) =>
        await db.IdempotencyRecords.Where(r => r.Key == key).ExecuteDeleteAsync(cancellationToken);
}
