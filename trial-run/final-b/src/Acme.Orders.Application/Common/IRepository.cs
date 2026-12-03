using Acme.Orders.Domain.Common;

namespace Acme.Orders.Application.Common;

public interface IRepository<T>
    where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<T>> ListAsync(PagedQuery query, CancellationToken cancellationToken);

    Task AddAsync(T entity, CancellationToken cancellationToken);

    void Update(T entity);

    void Delete(T entity);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
}
