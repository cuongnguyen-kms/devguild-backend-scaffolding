namespace Acme.Orders.Api.Middleware;

/// <summary>Forwards the correlation ID of the current request on outbound HTTP calls.</summary>
public sealed class OutboundCorrelationHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (accessor.HttpContext?.Items[CorrelationMiddleware.Header] is string id && !request.Headers.Contains(CorrelationMiddleware.Header))
        {
            request.Headers.Add(CorrelationMiddleware.Header, id);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
