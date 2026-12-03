using Acme.Orders.Application.Common;

namespace Acme.Orders.Infrastructure.ExternalReference;

internal sealed class CorrelationForwardingHandler(ICorrelationContext correlation) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (correlation.CorrelationId is { } id && !request.Headers.Contains(ICorrelationContext.HeaderName))
        {
            request.Headers.Add(ICorrelationContext.HeaderName, id);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
