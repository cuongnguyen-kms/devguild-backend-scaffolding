using Acme.Orders.Application.Common;

namespace Acme.Orders.Infrastructure.ExternalReference;

internal sealed class ExternalReferenceClient(HttpClient client) : IExternalReferenceClient
{
    public async Task<string> GetReferenceAsync(string code, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(new Uri($"references/{Uri.EscapeDataString(code)}", UriKind.Relative), cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new ExternalServiceException("The external reference service failed.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ExternalServiceException("The external reference service timed out.", exception);
        }
    }
}
