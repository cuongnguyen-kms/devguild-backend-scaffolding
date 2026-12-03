using System.Security.Cryptography;
using System.Text;
using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Http;

public sealed class IdempotencyFilter(IIdempotencyStore store, ICurrentUser currentUser) : IEndpointFilter
{
    private const string HeaderName = "Idempotency-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var http = context.HttpContext;
        var cancellationToken = http.RequestAborted;
        var headerValue = http.Request.Headers[HeaderName].ToString();
        if (http.GetEndpoint()?.Metadata.GetMetadata<IdempotentMetadata>() is null
            || !HttpMethods.IsPost(http.Request.Method)
            || string.IsNullOrWhiteSpace(headerValue))
        {
            return await next(context);
        }

        var key = $"{currentUser.Id}:{headerValue}";
        var hash = await HashRequestAsync(http.Request, cancellationToken);

        var existing = await store.FindAsync(key, cancellationToken);
        if (existing is null)
        {
            if (!await store.TryBeginAsync(key, hash, cancellationToken))
            {
                existing = await store.FindAsync(key, cancellationToken);
            }
        }

        if (existing is not null)
        {
            if (existing.RequestHash != hash)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "Idempotency key reused",
                    detail: "The Idempotency-Key was used with a different request.");
            }

            if (!existing.Completed)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Request in progress",
                    detail: "A request with the same Idempotency-Key is still running.");
            }

            return new StoredResponseResult(existing, replayed: true);
        }

        object? result;
        try
        {
            result = await next(context);
        }
        catch
        {
            await store.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        if (result is not IResult inner)
        {
            await store.DeleteAsync(key, CancellationToken.None);
            return result;
        }

        var captured = await CaptureAsync(http, inner, key, hash);
        if (captured.StatusCode is >= 200 and < 300)
        {
            await store.CompleteAsync(key, captured, CancellationToken.None);
        }
        else
        {
            await store.DeleteAsync(key, CancellationToken.None);
        }

        return new StoredResponseResult(captured, replayed: false);
    }

    private static async Task<IdempotencyRecord> CaptureAsync(HttpContext http, IResult inner, string key, string hash)
    {
        var original = http.Response.Body;
        await using var buffer = new MemoryStream();
        http.Response.Body = buffer;
        try
        {
            await inner.ExecuteAsync(http);
        }
        finally
        {
            http.Response.Body = original;
        }

        var response = http.Response;
        return new IdempotencyRecord(
            key,
            hash,
            Completed: true,
            response.StatusCode,
            response.ContentType,
            response.Headers.Location.ToString() is { Length: > 0 } location ? location : null,
            response.Headers.ETag.ToString() is { Length: > 0 } etag ? etag : null,
            buffer.ToArray());
    }

    private static async Task<string> HashRequestAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        request.Body.Position = 0;
        using var memory = new MemoryStream();
        await request.Body.CopyToAsync(memory, cancellationToken);
        request.Body.Position = 0;

        var head = Encoding.UTF8.GetBytes(request.Method + "\n" + request.Path.Value + "\n");
        var body = memory.ToArray();
        var input = new byte[head.Length + body.Length];
        head.CopyTo(input, 0);
        body.CopyTo(input, head.Length);
        return Convert.ToHexString(SHA256.HashData(input));
    }
}
