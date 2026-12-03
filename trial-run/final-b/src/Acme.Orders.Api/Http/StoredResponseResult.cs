using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Http;

internal sealed class StoredResponseResult(IdempotencyRecord record, bool replayed) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        var response = httpContext.Response;
        response.StatusCode = record.StatusCode;
        if (record.ContentType is not null)
        {
            response.ContentType = record.ContentType;
        }

        if (record.Location is not null)
        {
            response.Headers.Location = record.Location;
        }

        if (record.ETag is not null)
        {
            response.Headers.ETag = record.ETag;
        }

        if (replayed)
        {
            response.Headers["Idempotent-Replayed"] = "true";
        }

        if (record.Body is { Length: > 0 })
        {
            await response.Body.WriteAsync(record.Body, httpContext.RequestAborted);
        }
    }
}
