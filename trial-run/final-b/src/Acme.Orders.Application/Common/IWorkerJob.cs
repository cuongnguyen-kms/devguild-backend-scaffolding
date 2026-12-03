namespace Acme.Orders.Application.Common;

public interface IWorkerJob
{
    Task RunAsync(CancellationToken cancellationToken);
}
