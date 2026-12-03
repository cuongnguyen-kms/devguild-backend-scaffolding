using Acme.Orders.Application.Common;
using Asp.Versioning;

namespace Acme.Orders.Api.Filters;

/// <summary>Writes a success body as <c>{ "data": ..., "meta": ... }</c> (API03). Status and headers come from the inner result.</summary>
internal sealed class EnvelopeResult(IResult inner, object data) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        // Run the inner result against a null stream so its status code and headers (for example Location) are set,
        // then write the enveloped body.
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

        var apiVersion = httpContext.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion?.ToString();
        object body = data is IPagedResult page
            ? new
            {
                data = page.ItemsAsObjects,
                meta = new { apiVersion, page = page.Page, pageSize = page.PageSize, totalCount = page.TotalCount },
            }
            : new { data, meta = new { apiVersion } };
        await httpContext.Response.WriteAsJsonAsync(body, httpContext.RequestAborted);
    }
}
