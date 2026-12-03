using System.Text;

namespace Acme.Orders.Api.Http;

public sealed class StoredResponseResult(
    int statusCode,
    string? contentType,
    string? location,
    string? eTag,
    string? body,
    bool replayed) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var response = httpContext.Response;
        response.StatusCode = statusCode;
        if (contentType is not null)
        {
            response.ContentType = contentType;
        }

        if (location is not null)
        {
            response.Headers.Location = location;
        }

        if (eTag is not null)
        {
            response.Headers.ETag = eTag;
        }

        if (replayed)
        {
            response.Headers["Idempotent-Replayed"] = "true";
        }

        if (!string.IsNullOrEmpty(body))
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            response.ContentLength = bytes.Length;
            await response.Body.WriteAsync(bytes, httpContext.RequestAborted);
        }
    }
}
