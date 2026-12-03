using Acme.Orders.Application.Common;
using Asp.Versioning;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Acme.Orders.Api.Responses;

internal sealed class EnvelopeResult(IResult inner, object data, IPagedResult? paged) : IResult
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
        if (paged is not null)
        {
            meta["page"] = paged.Page;
            meta["pageSize"] = paged.PageSize;
            meta["totalCount"] = paged.TotalCount;
        }

        await httpContext.Response.WriteAsJsonAsync(new { data, meta }, httpContext.RequestAborted);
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

        var inner = result as IResult ?? (result is null ? null : Results.Ok(result));
        if (inner is IStatusCodeHttpResult { StatusCode: >= 200 and <= 299 and not 204 } and IValueHttpResult { Value: { } value })
        {
            if (value is IPagedResult paged)
            {
                return new EnvelopeResult(inner, paged.ItemsAsObjects.ToList(), paged);
            }

            return new EnvelopeResult(inner, value, null);
        }

        return inner ?? result;
    }
}
