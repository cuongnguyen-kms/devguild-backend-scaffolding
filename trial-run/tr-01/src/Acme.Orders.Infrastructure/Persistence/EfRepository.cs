using Acme.Orders.Application.Common;
using Acme.Orders.Domain;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Persistence;

/// <summary>Shared data-access base (D02 = ORM). Feature queries go in feature repositories.</summary>
public class EfRepository<T>(AppDbContext db) : IRepository<T>
    where T : BaseEntity
{
    protected AppDbContext Db { get; } = db;

    protected DbSet<T> Set => Db.Set<T>();

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await Set.FindAsync([id], cancellationToken);

    public Task<PagedResult<T>> ListAsync(PagedQuery query, CancellationToken cancellationToken) =>
        ListCoreAsync(Set.AsNoTracking(), query, cancellationToken);

    public async Task AddAsync(T entity, CancellationToken cancellationToken) =>
        await Set.AddAsync(entity, cancellationToken);

    public void Update(T entity)
    {
        if (Db.Entry(entity).State == EntityState.Detached)
        {
            Set.Update(entity);
        }
    }

    public void Delete(T entity) => Set.Remove(entity);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        Set.AnyAsync(e => e.Id == id, cancellationToken);

    /// <summary>Orders by the requested field. The base orders by ID. Feature repositories add their allow-list.</summary>
    protected virtual IOrderedQueryable<T> ApplySort(IQueryable<T> source, string? sort) =>
        source.OrderBy(e => e.Id);

    protected async Task<PagedResult<T>> ListCoreAsync(IQueryable<T> source, PagedQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var total = await source.LongCountAsync(cancellationToken);
        var items = await ApplySort(source, query.Sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<T>(items, query.Page, query.PageSize, total);
    }
}
