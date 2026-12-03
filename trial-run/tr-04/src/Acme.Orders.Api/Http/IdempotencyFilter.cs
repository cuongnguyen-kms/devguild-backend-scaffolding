using System.Security.Cryptography;
using System.Text;
using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Http;

public sealed class IdempotentMetadata;

internal sealed class StoredResponseResult(int statusCode, string? contentType, string? location, string? eTag, string? body, bool replayed) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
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
            await response.WriteAsync(body, Encoding.UTF8, httpContext.RequestAborted);
        }
    }
}

public sealed class IdempotencyFilter(IIdempotencyStore store, ICurrentUser currentUser) : IEndpointFilter
{
    private const string KeyHeader = "Idempotency-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var http = context.HttpContext;
        if (http.GetEndpoint()?.Metadata.GetMetadata<IdempotentMetadata>() is null
            || !http.Request.Headers.TryGetValue(KeyHeader, out var header)
            || string.IsNullOrWhiteSpace(header.ToString()))
        {
            return await next(context);
        }

        var headerValue = header.ToString();
        if (headerValue.Length > 200)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid Idempotency-Key", detail: "The key must be at most 200 characters.");
        }

        var cancellationToken = http.RequestAborted;
        var key = $"{currentUser.Id}:{headerValue}";
        var hash = await HashRequestAsync(http, cancellationToken);

        var existing = await store.GetAsync(key, cancellationToken);
        if (existing is null && !await store.TryBeginAsync(key, hash, cancellationToken))
        {
            existing = await store.GetAsync(key, cancellationToken);
        }
        else if (existing is null)
        {
            return await ExecuteAndStoreAsync(context, next, key);
        }

        if (existing is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: "A request with this key is in progress.");
        }

        if (existing.RequestHash != hash)
        {
            return Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "Idempotency key reused", detail: "The key was used with a different request.");
        }

        if (!existing.Completed)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: "A request with this key is in progress.");
        }

        return new StoredResponseResult(existing.StatusCode, existing.ContentType, existing.Location, existing.ETag, existing.Body, replayed: true);
    }

    private static async Task<string> HashRequestAsync(HttpContext http, CancellationToken cancellationToken)
    {
        http.Request.EnableBuffering();
        using var buffer = new MemoryStream();
        await http.Request.Body.CopyToAsync(buffer, cancellationToken);
        http.Request.Body.Position = 0;
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        sha.AppendData(Encoding.UTF8.GetBytes(http.Request.Method + "\n" + http.Request.Path.Value + "\n"));
        sha.AppendData(buffer.ToArray());
        return Convert.ToHexString(sha.GetHashAndReset());
    }

    private async Task<object?> ExecuteAndStoreAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next, string key)
    {
        var http = context.HttpContext;
        IResult result;
        try
        {
            var value = await next(context);
            result = value as IResult ?? Results.Ok(value);
        }
        catch
        {
            await store.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        var original = http.Response.Body;
        using var capture = new MemoryStream();
        http.Response.Body = capture;
        try
        {
            await result.ExecuteAsync(http);
        }
        finally
        {
            http.Response.Body = original;
        }

        var status = http.Response.StatusCode;
        var contentType = http.Response.ContentType;
        var location = http.Response.Headers.Location.ToString();
        var eTag = http.Response.Headers.ETag.ToString();
        var body = Encoding.UTF8.GetString(capture.ToArray());
        location = string.IsNullOrEmpty(location) ? null : location;
        eTag = string.IsNullOrEmpty(eTag) ? null : eTag;

        if (status is >= 200 and < 300)
        {
            await store.CompleteAsync(key, status, contentType, location, eTag, body, CancellationToken.None);
        }
        else
        {
            await store.DeleteAsync(key, CancellationToken.None);
        }

        return new StoredResponseResult(status, contentType, location, eTag, body, replayed: false);
    }
}
