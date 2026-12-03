using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Filters;

/// <summary>Marks an endpoint that honours the <c>Idempotency-Key</c> header.</summary>
public sealed class IdempotentMetadata;

/// <summary>
/// Idempotency for POST endpoints (API-10). It runs outside the success envelope filter, so it stores the final response.
/// </summary>
public sealed class IdempotencyFilter(IIdempotencyStore store, ICurrentUser currentUser) : IEndpointFilter
{
    public const string HeaderName = "Idempotency-Key";
    private const int MaxKeyLength = 200;
    private static readonly string[] ReplayedHeaders = ["Content-Type", "Location", "ETag"];

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var http = context.HttpContext;
        var idempotent = http.GetEndpoint()?.Metadata.GetMetadata<IdempotentMetadata>() is not null;
        var header = http.Request.Headers[HeaderName].ToString();
        if (!idempotent || string.IsNullOrWhiteSpace(header))
        {
            return await next(context);
        }

        if (header.Length > MaxKeyLength)
        {
            throw new BadHttpRequestException($"{HeaderName} must be at most {MaxKeyLength} characters.");
        }

        var key = $"{currentUser.Id}:{header}";
        var hash = await ComputeHashAsync(http);
        var begin = await store.BeginAsync(key, hash, http.RequestAborted);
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
                    detail: "A request with the same Idempotency-Key is still being processed.");
        }

        try
        {
            var result = await next(context);
            var captured = await CaptureAsync(http, result);
            if (captured.StatusCode is >= 200 and < 300)
            {
                await store.CompleteAsync(key, captured, CancellationToken.None);
            }
            else
            {
                await store.AbandonAsync(key, CancellationToken.None);
            }

            return new StoredResponseResult(captured, replayed: false);
        }
        catch
        {
            await store.AbandonAsync(key, CancellationToken.None);
            throw;
        }
    }

    private static async Task<string> ComputeHashAsync(HttpContext http)
    {
        http.Request.EnableBuffering();
        using var buffer = new MemoryStream();
        await http.Request.Body.CopyToAsync(buffer, http.RequestAborted);
        http.Request.Body.Position = 0;

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes(http.Request.Method + "\n" + http.Request.Path.Value + "\n"));
        hash.AppendData(buffer.ToArray());
        return Convert.ToHexString(hash.GetHashAndReset()).ToLower(CultureInfo.InvariantCulture);
    }

    private static async Task<StoredResponse> CaptureAsync(HttpContext http, object? result)
    {
        var original = http.Response.Body;
        using var buffer = new MemoryStream();
        http.Response.Body = buffer;
        try
        {
            if (result is IResult executable)
            {
                await executable.ExecuteAsync(http);
            }
        }
        finally
        {
            http.Response.Body = original;
        }

        var headers = new Dictionary<string, string>();
        foreach (var name in ReplayedHeaders)
        {
            if (http.Response.Headers.TryGetValue(name, out var value) && value.Count > 0)
            {
                headers[name] = value.ToString();
            }
        }

        return new StoredResponse(http.Response.StatusCode, headers, buffer.ToArray());
    }
}
