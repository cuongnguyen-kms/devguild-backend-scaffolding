namespace Acme.Orders.Application.Common;

public interface IExternalReferenceClient
{
    Task<string?> GetReferenceAsync(string code, CancellationToken cancellationToken);
}
