using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Idempotency;

internal sealed class EfIdempotencyStore(AppDbContext db, TimeProvider timeProvider) : IIdempotencyStore
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public async Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await db.Set<IdempotencyRecordEntity>()
            .Where(r => r.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
        var row = await db.Set<IdempotencyRecordEntity>().AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == key, cancellationToken);
        return row is null
            ? null
            : new IdempotencyRecord(row.Key, row.RequestHash, row.Completed, row.StatusCode, row.ContentType, row.Location, row.ETag, row.Body);
    }

    public async Task<bool> TryBeginAsync(string key, string requestHash, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var entity = new IdempotencyRecordEntity
        {
            Key = key,
            RequestHash = requestHash,
            CreatedAt = now,
            ExpiresAt = now.Add(Lifetime),
        };
        db.Set<IdempotencyRecordEntity>().Add(entity);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (ConflictException)
        {
            db.Entry(entity).State = EntityState.Detached;
            return false;
        }
    }

    public async Task CompleteAsync(
        string key,
        int statusCode,
        string? contentType,
        string? location,
        string? eTag,
        string body,
        CancellationToken cancellationToken) =>
        await db.Set<IdempotencyRecordEntity>()
            .Where(r => r.Key == key)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(r => r.Completed, true)
                    .SetProperty(r => r.StatusCode, statusCode)
                    .SetProperty(r => r.ContentType, contentType)
                    .SetProperty(r => r.Location, location)
                    .SetProperty(r => r.ETag, eTag)
                    .SetProperty(r => r.Body, body),
                cancellationToken);

    public async Task DeleteAsync(string key, CancellationToken cancellationToken) =>
        await db.Set<IdempotencyRecordEntity>()
            .Where(r => r.Key == key)
            .ExecuteDeleteAsync(cancellationToken);
}
