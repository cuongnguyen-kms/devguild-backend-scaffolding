namespace Acme.Orders.Application.Common;

public interface IWorkerJob
{
    Task ExecuteAsync(CancellationToken cancellationToken);
}
