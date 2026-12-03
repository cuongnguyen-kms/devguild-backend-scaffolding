using Acme.Orders.Domain;

namespace Acme.Orders.Application.Common;

/// <summary>Raised when an entity does not exist, or is not visible to the caller.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException()
    {
    }

    public NotFoundException(string message)
        : base(message)
    {
    }

    public NotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Raised when a change conflicts with the current state (stale update, duplicate value).</summary>
public sealed class ConflictException : Exception
{
    public ConflictException()
    {
    }

    public ConflictException(string message)
        : base(message)
    {
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Raised when a precondition header (If-Match) does not match the current row version.</summary>
public sealed class PreconditionFailedException : Exception
{
    public PreconditionFailedException()
    {
    }

    public PreconditionFailedException(string message)
        : base(message)
    {
    }

    public PreconditionFailedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Raised when an external system fails. Provider errors are mapped to this type.</summary>
public sealed class ExternalServiceException : Exception
{
    public ExternalServiceException()
    {
    }

    public ExternalServiceException(string message)
        : base(message)
    {
    }

    public ExternalServiceException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>The user who makes the current call.</summary>
public interface ICurrentUser
{
    /// <summary>User id, or "system" when no user is signed in.</summary>
    string Id { get; }
}

/// <summary>The correlation id of the current call (O03).</summary>
public interface ICorrelationContext
{
    string? CorrelationId { get; }
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IDataSeeder
{
    Task SeedAsync(CancellationToken cancellationToken);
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
