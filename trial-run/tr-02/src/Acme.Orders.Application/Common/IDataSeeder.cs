namespace Acme.Orders.Application.Common;

public interface IDataSeeder
{
    Task SeedAsync(CancellationToken cancellationToken);
}
