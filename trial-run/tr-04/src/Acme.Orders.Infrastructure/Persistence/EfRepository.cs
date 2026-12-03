using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Persistence;

internal class EfRepository<T>(AppDbContext db) : IRepository<T>
    where T : BaseEntity
{
    protected AppDbContext Db { get; } = db;

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await Db.Set<T>().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<PagedResult<T>> ListAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var set = Db.Set<T>().AsNoTracking();
        var total = await set.LongCountAsync(cancellationToken);
        var items = await set
            .OrderBy(e => e.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<T>(items, query.Page, query.PageSize, total);
    }

    public async Task AddAsync(T entity, CancellationToken cancellationToken) =>
        await Db.Set<T>().AddAsync(entity, cancellationToken);

    public void Update(T entity) => Db.Set<T>().Update(entity);

    public void Delete(T entity) => Db.Set<T>().Remove(entity);

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        await Db.Set<T>().AnyAsync(e => e.Id == id, cancellationToken);
}
