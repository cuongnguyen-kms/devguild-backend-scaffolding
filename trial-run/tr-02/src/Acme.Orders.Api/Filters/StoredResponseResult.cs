using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Filters;

/// <summary>Writes a stored response again (an idempotent replay), or the first response right after it was stored.</summary>
internal sealed class StoredResponseResult(StoredResponse stored, bool replayed) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        httpContext.Response.StatusCode = stored.StatusCode;
        foreach (var (name, value) in stored.Headers)
        {
            httpContext.Response.Headers[name] = value;
        }

        if (replayed)
        {
            httpContext.Response.Headers["Idempotent-Replayed"] = "true";
        }

        await httpContext.Response.Body.WriteAsync(stored.Body, httpContext.RequestAborted);
    }
}
