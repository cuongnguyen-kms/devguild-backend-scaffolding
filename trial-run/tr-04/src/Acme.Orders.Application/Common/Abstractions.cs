using Acme.Orders.Domain.Common;

namespace Acme.Orders.Application.Common;

public interface ICurrentUser
{
    string Id { get; }
}

public interface ICorrelationContext
{
    string? CorrelationId { get; }
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}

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

public interface IDataSeeder
{
    Task SeedAsync(CancellationToken cancellationToken);
}

public static class DevelopmentUsers
{
    public const string SeedOwnerId = "dev-user";
}

public static class Permissions
{
    public const string ProductsRead = "products:read";

    public const string ProductsWrite = "products:write";

    public const string ProductsDelete = "products:delete";
}

public interface IExternalReferenceClient
{
    Task<string> GetReferenceAsync(string code, CancellationToken cancellationToken);
}

public interface IWorkerJob
{
    Task RunAsync(CancellationToken cancellationToken);
}
