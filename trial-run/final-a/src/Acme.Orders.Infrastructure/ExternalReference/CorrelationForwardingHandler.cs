using Acme.Orders.Application.Common;

namespace Acme.Orders.Infrastructure.ExternalReference;

public sealed class CorrelationForwardingHandler(ICorrelationContext correlation) : DelegatingHandler
{
    public const string Header = "X-Correlation-ID";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var id = correlation.CorrelationId;
        if (!string.IsNullOrWhiteSpace(id) && !request.Headers.Contains(Header))
        {
            request.Headers.Add(Header, id);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
