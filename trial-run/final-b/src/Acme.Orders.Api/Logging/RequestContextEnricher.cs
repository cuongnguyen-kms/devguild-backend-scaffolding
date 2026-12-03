using System.Diagnostics;
using Acme.Orders.Api.Http;
using Serilog.Core;
using Serilog.Events;

namespace Acme.Orders.Api.Logging;

internal sealed class RequestContextEnricher(IHttpContextAccessor? accessor) : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(propertyFactory);

        var http = accessor?.HttpContext;
        Add(logEvent, propertyFactory, "correlationId", http?.Items[CorrelationMiddleware.Header] as string);
        Add(logEvent, propertyFactory, "traceId", Activity.Current?.TraceId.ToString());
        Add(logEvent, propertyFactory, "userId", http?.User.FindFirst("sub")?.Value);
    }

    private static void Add(LogEvent logEvent, ILogEventPropertyFactory factory, string name, string? value)
    {
        if (value is not null)
        {
            logEvent.AddPropertyIfAbsent(factory.CreateProperty(name, value));
        }
    }
}
