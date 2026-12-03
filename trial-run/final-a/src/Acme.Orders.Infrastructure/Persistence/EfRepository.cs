using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Persistence;

public class EfRepository<T>(AppDbContext db) : IRepository<T>
    where T : BaseEntity
{
    protected AppDbContext Db => db;

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<T>().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<PagedResult<T>> ListAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var total = await db.Set<T>().LongCountAsync(cancellationToken);
        var items = await db.Set<T>()
            .AsNoTracking()
            .OrderBy(e => e.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<T>(items, query.Page, query.PageSize, total);
    }

    public async Task AddAsync(T entity, CancellationToken cancellationToken) =>
        await db.Set<T>().AddAsync(entity, cancellationToken);

    public void Update(T entity) => db.Set<T>().Update(entity);

    public void Delete(T entity) => db.Set<T>().Remove(entity);

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<T>().AnyAsync(e => e.Id == id, cancellationToken);
}
