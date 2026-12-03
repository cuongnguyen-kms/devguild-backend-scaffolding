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

public interface IDataSeeder
{
    Task SeedAsync(CancellationToken cancellationToken);
}
