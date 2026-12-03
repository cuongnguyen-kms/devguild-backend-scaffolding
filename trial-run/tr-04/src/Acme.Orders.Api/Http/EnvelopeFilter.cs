using Acme.Orders.Application.Common;
using Asp.Versioning;

namespace Acme.Orders.Api.Http;

internal sealed class EnvelopeResult(IResult inner, object data) : IResult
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

        var apiVersion = httpContext.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion?.ToString("VV", System.Globalization.CultureInfo.InvariantCulture);
        object body = data is IPagedResult paged
            ? new
            {
                data = paged.UntypedItems,
                meta = new { apiVersion, page = paged.Page, pageSize = paged.PageSize, totalCount = paged.TotalCount },
            }
            : new { data, meta = new { apiVersion } };
        await httpContext.Response.WriteAsJsonAsync(body, httpContext.RequestAborted);
    }
}

public sealed class SuccessEnvelopeFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var result = await next(context);
        if (HttpMethods.IsHead(context.HttpContext.Request.Method))
        {
            return result;
        }

        if (result is IResult inner
            and IStatusCodeHttpResult { StatusCode: >= 200 and < 300 and not 204 }
            and IValueHttpResult { Value: { } value })
        {
            return new EnvelopeResult(inner, value);
        }

        return result;
    }
}
