namespace Acme.Orders.Application.Common;

/// <summary>Sample integration with an external system (B03). Implemented over HTTP in Infrastructure.</summary>
public interface IExternalReferenceClient
{
    /// <summary>Returns the reference price of a SKU, or null when the external system does not know it.</summary>
    Task<decimal?> GetReferencePriceAsync(string sku, CancellationToken cancellationToken);
}
