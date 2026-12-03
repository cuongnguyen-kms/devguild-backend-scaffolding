using Acme.Orders.Application.Common;

namespace Acme.Orders.Infrastructure.Integrations;

internal sealed class ExternalReferenceClient(HttpClient httpClient) : IExternalReferenceClient
{
    public async Task<string> GetStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(new Uri("status", UriKind.Relative), cancellationToken);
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
