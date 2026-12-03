using System.Security.Cryptography;
using System.Text;
using Acme.Orders.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Http;

public sealed class IdempotencyFilter(
    IIdempotencyStore store,
    ICurrentUser currentUser,
    IProblemDetailsService problemDetails,
    TimeProvider timeProvider) : IEndpointFilter
{
    public const string HeaderName = "Idempotency-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var cancellationToken = http.RequestAborted;
        if (!HttpMethods.IsPost(http.Request.Method)
            || http.GetEndpoint()?.Metadata.GetMetadata<IdempotentMetadata>() is null
            || string.IsNullOrWhiteSpace(http.Request.Headers[HeaderName].ToString()))
        {
            return await next(context);
        }

        var key = $"{currentUser.Id}:{http.Request.Headers[HeaderName]}";
        var hash = await HashRequestAsync(http, cancellationToken);

        if (!await store.TryBeginAsync(key, hash, cancellationToken))
        {
            var existing = await store.GetAsync(key, cancellationToken);
            if (existing is null)
            {
                return await ProblemAsync(http, StatusCodes.Status409Conflict, "Conflict", "The request is already being processed.");
            }

            if (!string.Equals(existing.RequestHash, hash, StringComparison.Ordinal))
            {
                return await ProblemAsync(
                    http,
                    StatusCodes.Status422UnprocessableEntity,
                    "Idempotency key reused",
                    "The idempotency key was used with a different request.");
            }

            if (!existing.Completed)
            {
                return await ProblemAsync(http, StatusCodes.Status409Conflict, "Conflict", "The request is already being processed.");
            }

            return new StoredResponseResult(existing.StatusCode, existing.ContentType, existing.Location, existing.ETag, existing.Body, replayed: true);
        }

        try
        {
            var result = await next(context);
            if (result is not IResult inner)
            {
                await store.DeleteAsync(key, cancellationToken);
                return result;
            }

            var captured = await CaptureAsync(http, inner);
            if (captured.StatusCode is >= 200 and < 300)
            {
                var record = new IdempotencyRecord(
                    key,
                    hash,
                    Completed: true,
                    captured.StatusCode,
                    captured.ContentType,
                    captured.Location,
                    captured.ETag,
                    captured.Body,
                    timeProvider.GetUtcNow().AddHours(24));
                await store.CompleteAsync(key, record, cancellationToken);
            }
            else
            {
                await store.DeleteAsync(key, cancellationToken);
            }

            return new StoredResponseResult(captured.StatusCode, captured.ContentType, captured.Location, captured.ETag, captured.Body, replayed: false);
        }
        catch
        {
            await store.DeleteAsync(key, CancellationToken.None);
            throw;
        }
    }

    private static async Task<string> HashRequestAsync(HttpContext http, CancellationToken cancellationToken)
    {
        http.Request.Body.Position = 0;
        using var memory = new MemoryStream();
        await http.Request.Body.CopyToAsync(memory, cancellationToken);
        http.Request.Body.Position = 0;

        var prefix = Encoding.UTF8.GetBytes($"{http.Request.Method}\n{http.Request.Path}\n");
        var bytes = new byte[prefix.Length + memory.Length];
        prefix.CopyTo(bytes, 0);
        memory.ToArray().CopyTo(bytes, prefix.Length);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private static async Task<(int StatusCode, string? ContentType, string? Location, string? ETag, string? Body)> CaptureAsync(
        HttpContext http,
        IResult result)
    {
        var original = http.Response.Body;
        using var memory = new MemoryStream();
        http.Response.Body = memory;
        try
        {
            await result.ExecuteAsync(http);
        }
        finally
        {
            http.Response.Body = original;
        }

        var response = http.Response;
        var body = memory.Length == 0 ? null : Encoding.UTF8.GetString(memory.ToArray());
        return (
            response.StatusCode,
            response.ContentType,
            response.Headers.Location.ToString() is { Length: > 0 } location ? location : null,
            response.Headers.ETag.ToString() is { Length: > 0 } eTag ? eTag : null,
            body);
    }

    private async Task<object?> ProblemAsync(HttpContext http, int status, string title, string detail)
    {
        http.Response.StatusCode = status;
        await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail },
        });
        return Results.Empty;
    }
}
