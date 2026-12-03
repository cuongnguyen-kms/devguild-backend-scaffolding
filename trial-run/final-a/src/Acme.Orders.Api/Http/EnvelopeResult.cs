using Asp.Versioning;

namespace Acme.Orders.Api.Http;

public sealed class EnvelopeResult(IResult inner, object data, IReadOnlyDictionary<string, object?>? extraMeta = null) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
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
        if (extraMeta is not null)
        {
            foreach (var (key, value) in extraMeta)
            {
                meta[key] = value;
            }
        }

        await httpContext.Response.WriteAsJsonAsync(new { data, meta }, httpContext.RequestAborted);
    }
}
