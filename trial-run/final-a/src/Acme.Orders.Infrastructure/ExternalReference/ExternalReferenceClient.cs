using System.Net;
using Acme.Orders.Application.Common;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Acme.Orders.Infrastructure.ExternalReference;

public sealed class ExternalReferenceClient(HttpClient client) : IExternalReferenceClient
{
    public async Task<string?> GetReferenceAsync(string code, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        try
        {
            using var response = await client.GetAsync(
                new Uri($"references/{Uri.EscapeDataString(code)}", UriKind.Relative),
                cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or TimeoutRejectedException or BrokenCircuitException
            || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new ExternalServiceException("The external reference service failed.", exception);
        }
    }
}
