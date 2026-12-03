namespace Acme.Orders.Application.Common;

public interface IExternalReferenceClient
{
    Task<string> GetReferenceNameAsync(string reference, CancellationToken cancellationToken);
}
