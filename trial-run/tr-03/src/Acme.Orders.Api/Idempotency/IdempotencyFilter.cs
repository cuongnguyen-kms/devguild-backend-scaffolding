using System.Security.Cryptography;
using System.Text;
using Acme.Orders.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Idempotency;

public sealed class IdempotentMetadata
{
}

internal sealed class StoredResponseResult(StoredResponse stored, bool replayed) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        var response = httpContext.Response;
        response.StatusCode = stored.StatusCode;
        if (stored.ContentType is not null)
        {
            response.ContentType = stored.ContentType;
        }

        if (stored.Location is not null)
        {
            response.Headers.Location = stored.Location;
        }

        if (stored.ETag is not null)
        {
            response.Headers.ETag = stored.ETag;
        }

        if (replayed)
        {
            response.Headers["Idempotent-Replayed"] = "true";
        }

        await response.WriteAsync(stored.Body, Encoding.UTF8, httpContext.RequestAborted);
    }
}

public sealed class IdempotencyFilter(IIdempotencyStore store, ICurrentUser currentUser) : IEndpointFilter
{
    public const string HeaderName = "Idempotency-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var http = context.HttpContext;
        if (http.GetEndpoint()?.Metadata.GetMetadata<IdempotentMetadata>() is null
            || !HttpMethods.IsPost(http.Request.Method)
            || !http.Request.Headers.TryGetValue(HeaderName, out var header)
            || string.IsNullOrWhiteSpace(header.ToString()))
        {
            return await next(context);
        }

        var ct = http.RequestAborted;
        var key = $"{currentUser.Id}:{header}";
        var hash = await HashRequestAsync(http, ct);

        var begin = await store.BeginAsync(key, hash, ct);
        switch (begin.Outcome)
        {
            case IdempotencyOutcome.Replay:
                return new StoredResponseResult(begin.Response!, replayed: true);
            case IdempotencyOutcome.HashMismatch:
                return Results.Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "Idempotency key reused",
                    detail: "The Idempotency-Key was already used with a different request.");
            case IdempotencyOutcome.InProgress:
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Request in progress",
                    detail: "A request with this Idempotency-Key is still being processed.");
        }

        try
        {
            var result = await next(context);
            var inner = result as IResult ?? Results.Ok(result);

            var original = http.Response.Body;
            using var buffer = new MemoryStream();
            http.Response.Body = buffer;
            try
            {
                await inner.ExecuteAsync(http);
            }
            finally
            {
                http.Response.Body = original;
            }

            var status = http.Response.StatusCode;
            var stored = new StoredResponse(
                status,
                http.Response.ContentType,
                http.Response.Headers.Location.ToString() is { Length: > 0 } location ? location : null,
                http.Response.Headers.ETag.ToString() is { Length: > 0 } etag ? etag : null,
                Encoding.UTF8.GetString(buffer.ToArray()));

            if (status is >= 200 and <= 299)
            {
                await store.CompleteAsync(key, stored, ct);
            }
            else
            {
                await store.AbandonAsync(key, ct);
            }

            return new StoredResponseResult(stored, replayed: false);
        }
        catch
        {
            await store.AbandonAsync(key, CancellationToken.None);
            throw;
        }
    }

    private static async Task<string> HashRequestAsync(HttpContext http, CancellationToken cancellationToken)
    {
        var request = http.Request;
        byte[] body;
        if (request.Body.CanSeek)
        {
            request.Body.Position = 0;
            using var ms = new MemoryStream();
            await request.Body.CopyToAsync(ms, cancellationToken);
            request.Body.Position = 0;
            body = ms.ToArray();
        }
        else
        {
            body = [];
        }

        var head = Encoding.UTF8.GetBytes($"{request.Method}\n{request.Path}\n");
        return Convert.ToHexString(SHA256.HashData([.. head, .. body]));
    }
}
