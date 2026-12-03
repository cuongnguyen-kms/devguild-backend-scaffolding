using System.ComponentModel.DataAnnotations;
using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure.Idempotency;

public sealed class IdempotencySettings
{
    public const string SectionName = "Idempotency";

    [Range(1, 720)]
    public required int RetentionHours { get; init; }
}

internal sealed class IdempotencyStore(AppDbContext db, TimeProvider timeProvider, IOptions<IdempotencySettings> settings) : IIdempotencyStore
{
    public async Task<IdempotencyBeginResult> BeginAsync(string key, string requestHash, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await db.Set<IdempotencyRecord>().Where(r => r.Key == key && r.ExpiresAt < now).ExecuteDeleteAsync(cancellationToken);

        var existing = await db.Set<IdempotencyRecord>().AsNoTracking().FirstOrDefaultAsync(r => r.Key == key, cancellationToken);
        if (existing is not null)
        {
            return ToResult(existing, requestHash);
        }

        db.Add(new IdempotencyRecord
        {
            Key = key,
            RequestHash = requestHash,
            Completed = false,
            CreatedAt = now,
            ExpiresAt = now.AddHours(settings.Value.RetentionHours),
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new IdempotencyBeginResult(IdempotencyOutcome.Started);
        }
        catch (ConflictException)
        {
            db.ChangeTracker.Clear();
            var winner = await db.Set<IdempotencyRecord>().AsNoTracking().FirstOrDefaultAsync(r => r.Key == key, cancellationToken);
            return winner is null
                ? new IdempotencyBeginResult(IdempotencyOutcome.InProgress)
                : ToResult(winner, requestHash);
        }
    }

    public async Task CompleteAsync(string key, StoredResponse response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);
        await db.Set<IdempotencyRecord>().Where(r => r.Key == key).ExecuteUpdateAsync(
            s => s
                .SetProperty(r => r.Completed, true)
                .SetProperty(r => r.StatusCode, response.StatusCode)
                .SetProperty(r => r.ContentType, response.ContentType)
                .SetProperty(r => r.Location, response.Location)
                .SetProperty(r => r.ETag, response.ETag)
                .SetProperty(r => r.Body, response.Body),
            cancellationToken);
    }

    public async Task AbandonAsync(string key, CancellationToken cancellationToken) =>
        await db.Set<IdempotencyRecord>().Where(r => r.Key == key).ExecuteDeleteAsync(cancellationToken);

    private static IdempotencyBeginResult ToResult(IdempotencyRecord record, string requestHash)
    {
        if (!string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal))
        {
            return new IdempotencyBeginResult(IdempotencyOutcome.HashMismatch);
        }

        return record.Completed
            ? new IdempotencyBeginResult(
                IdempotencyOutcome.Replay,
                new StoredResponse(record.StatusCode, record.ContentType, record.Location, record.ETag, record.Body ?? string.Empty))
            : new IdempotencyBeginResult(IdempotencyOutcome.InProgress);
    }
}
