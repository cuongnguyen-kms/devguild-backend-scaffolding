using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Idempotency;

public sealed class EfIdempotencyStore(AppDbContext db, TimeProvider timeProvider) : IIdempotencyStore
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public async Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var entity = await db.Set<IdempotencyRecordEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == key && r.ExpiresAt > now, cancellationToken);
        return entity is null
            ? null
            : new IdempotencyRecord(
                entity.Key,
                entity.RequestHash,
                entity.Completed,
                entity.StatusCode,
                entity.ContentType,
                entity.Location,
                entity.ETag,
                entity.Body,
                entity.ExpiresAt);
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

    public async Task CompleteAsync(string key, IdempotencyRecord response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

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
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        await db.Set<IdempotencyRecordEntity>()
            .Where(r => r.Key == key)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
