using System.Net.Http.Json;
using Acme.Orders.Application.Common;
using Polly.Timeout;

namespace Acme.Orders.Infrastructure.ExternalReference;

internal sealed class ExternalReferenceClient(HttpClient client) : IExternalReferenceClient
{
    public async Task<string> GetReferenceNameAsync(string reference, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        try
        {
            var response = await client.GetFromJsonAsync<ReferenceResponse>(
                $"references/{Uri.EscapeDataString(reference)}",
                cancellationToken);
            return response?.Name ?? throw new ExternalServiceException("The reference service returned no name.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutRejectedException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new ExternalServiceException("The reference service failed.", exception);
        }
    }

    private sealed record ReferenceResponse(string? Name);
}
