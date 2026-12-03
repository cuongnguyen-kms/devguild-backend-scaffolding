namespace Acme.Orders.Application.Common;

/// <summary>Sample external system integration (INT-03). Provider errors surface as <see cref="ExternalServiceException"/>.</summary>
public interface IExternalReferenceClient
{
    Task<string> GetStatusAsync(CancellationToken cancellationToken);
}
