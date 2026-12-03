using Acme.Orders.Application.Common;

namespace Acme.Orders.Infrastructure.ExternalReference;

internal sealed class CorrelationForwardingHandler(ICorrelationContext correlation) : DelegatingHandler
{
    private const string Header = "X-Correlation-ID";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (correlation.CorrelationId is { } id && !request.Headers.Contains(Header))
        {
            request.Headers.Add(Header, id);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
