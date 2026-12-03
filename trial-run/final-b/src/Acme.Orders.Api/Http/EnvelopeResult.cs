using Asp.Versioning;

namespace Acme.Orders.Api.Http;

internal sealed class EnvelopeResult(IResult inner, object data, IReadOnlyDictionary<string, object?>? pagingMeta = null) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        var original = httpContext.Response.Body;
        httpContext.Response.Body = Stream.Null;
        try
        {
            await inner.ExecuteAsync(httpContext);
        }
        finally
        {
            httpContext.Response.Body = original;
        }

        var meta = new Dictionary<string, object?>
        {
            ["apiVersion"] = httpContext.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion?.ToString(),
        };
        if (pagingMeta is not null)
        {
            foreach (var (key, value) in pagingMeta)
            {
                meta[key] = value;
            }
        }

        await httpContext.Response.WriteAsJsonAsync(new { data, meta }, httpContext.RequestAborted);
    }
}
