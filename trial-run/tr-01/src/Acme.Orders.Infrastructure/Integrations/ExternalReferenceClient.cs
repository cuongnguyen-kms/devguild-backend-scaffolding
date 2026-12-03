using System.Net;
using System.Net.Http.Json;
using Acme.Orders.Application.Common;

namespace Acme.Orders.Infrastructure.Integrations;

/// <summary>Typed HTTP client for the sample external system. Provider errors map to application errors.</summary>
internal sealed class ExternalReferenceClient(HttpClient httpClient) : IExternalReferenceClient
{
    public async Task<decimal?> GetReferencePriceAsync(string sku, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        try
        {
            using var response = await httpClient.GetAsync(new Uri($"prices/{Uri.EscapeDataString(sku)}", UriKind.Relative), cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<ReferencePrice>(cancellationToken);
            return body?.Price;
        }
        catch (HttpRequestException exception)
        {
            throw new ExternalServiceException("The reference price service failed.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ExternalServiceException("The reference price service timed out.", exception);
        }
    }

    private sealed record ReferencePrice(decimal Price);
}

/// <summary>Forwards the correlation id on outbound calls (O03).</summary>
internal sealed class CorrelationDelegatingHandler(ICorrelationContext correlation) : DelegatingHandler
{
    public const string HeaderName = "X-Correlation-ID";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var id = correlation.CorrelationId;
        if (!string.IsNullOrEmpty(id) && !request.Headers.Contains(HeaderName))
        {
            request.Headers.Add(HeaderName, id);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
