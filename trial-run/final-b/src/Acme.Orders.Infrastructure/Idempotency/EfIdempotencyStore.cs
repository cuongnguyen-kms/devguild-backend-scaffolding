using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Idempotency;

internal sealed class EfIdempotencyStore(AppDbContext db, TimeProvider timeProvider) : IIdempotencyStore
{
    private static readonly TimeSpan Retention = TimeSpan.FromHours(24);

    public async Task<IdempotencyRecord?> FindAsync(string key, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var entity = await db.Set<IdempotencyRecordEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == key && r.ExpiresAt > now, cancellationToken);
        return entity is null
            ? null
            : new IdempotencyRecord(entity.Key, entity.RequestHash, entity.Completed, entity.StatusCode, entity.ContentType, entity.Location, entity.ETag, entity.Body);
    }

    public async Task<bool> TryBeginAsync(string key, string requestHash, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await db.Set<IdempotencyRecordEntity>()
            .Where(r => r.Key == key && r.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

        var entity = new IdempotencyRecordEntity
        {
            Key = key,
            RequestHash = requestHash,
            CreatedAt = now,
            ExpiresAt = now.Add(Retention),
        };
        await db.Set<IdempotencyRecordEntity>().AddAsync(entity, cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            db.Entry(entity).State = EntityState.Detached;
            return true;
        }
        catch (ConflictException)
        {
            db.Entry(entity).State = EntityState.Detached;
            return false;
        }
    }

    public async Task CompleteAsync(string key, IdempotencyRecord response, CancellationToken cancellationToken) =>
        await db.Set<IdempotencyRecordEntity>()
            .Where(r => r.Key == key)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(r => r.Completed, true)
                    .SetProperty(r => r.StatusCode, response.StatusCode)
                    .SetProperty(r => r.ContentType, response.ContentType)
                    .SetProperty(r => r.Location, response.Location)
                    .SetProperty(r => r.ETag, response.ETag)
                    .SetProperty(r => r.Body, response.Body),
                cancellationToken);

    public async Task DeleteAsync(string key, CancellationToken cancellationToken) =>
        await db.Set<IdempotencyRecordEntity>()
            .Where(r => r.Key == key)
            .ExecuteDeleteAsync(cancellationToken);

    public async Task<int> DeleteExpiredAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        return await db.Set<IdempotencyRecordEntity>()
            .Where(r => r.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
