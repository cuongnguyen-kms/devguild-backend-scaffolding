using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Acme.Orders.Api.Settings;
using Acme.Orders.Application.Common;
using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Api.Http;

/// <summary>Success envelope (API03): { data, meta }. Written by this one filter, never by hand per endpoint.</summary>
internal sealed class SuccessEnvelopeFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var result = await next(context);
        if (result is not IValueHttpResult { Value: not null } valueResult
            || result is not IStatusCodeHttpResult { StatusCode: StatusCodes.Status200OK or StatusCodes.Status201Created } statusResult)
        {
            return result;
        }

        var meta = new Dictionary<string, object?>
        {
            ["apiVersion"] = context.HttpContext.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion?.ToString(),
        };
        object? data = valueResult.Value;
        if (data is IPagedResult paged)
        {
            data = paged.Items;
            meta["page"] = paged.Page;
            meta["pageSize"] = paged.PageSize;
            meta["totalCount"] = paged.TotalCount;
        }

        var envelope = new { data, meta };
        if (statusResult.StatusCode == StatusCodes.Status201Created)
        {
            var location = result.GetType().GetProperty("Location")?.GetValue(result) as string;
            return Results.Created(location, envelope);
        }

        return Results.Ok(envelope);
    }
}

/// <summary>Validates the request object with FluentValidation (API06). A failure becomes a 400 with field errors.</summary>
internal sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
    where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var argument = context.Arguments.OfType<T>().FirstOrDefault();
        if (argument is not null)
        {
            var validation = await validator.ValidateAsync(argument, context.HttpContext.RequestAborted);
            if (!validation.IsValid)
            {
                throw new ValidationException(validation.Errors);
            }
        }

        return await next(context);
    }
}

/// <summary>Adds Deprecation and Sunset headers when the requested API version is marked deprecated.</summary>
internal sealed class DeprecationHeadersFilter(IOptions<DeprecationSettings> settings) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var requested = context.HttpContext.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion;
        var metadata = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<ApiVersionMetadata>();
        var deprecated = metadata?.Map(ApiVersionMapping.Explicit).DeprecatedApiVersions;
        if (requested is not null && deprecated is not null && deprecated.Contains(requested))
        {
            context.HttpContext.Response.Headers["Deprecation"] = "true";
            if (!string.IsNullOrWhiteSpace(settings.Value.Sunset))
            {
                context.HttpContext.Response.Headers["Sunset"] = settings.Value.Sunset;
            }
        }

        return await next(context);
    }
}

/// <summary>
/// Idempotency-Key support for POST endpoints (API07.IDEM). Stores the key, a hash of the body and the response for 24 hours.
/// A replay returns the stored response, a different body returns 422, a concurrent duplicate returns 409.
/// </summary>
internal sealed class IdempotencyFilter(IIdempotencyStore store) : IEndpointFilter
{
    public const string HeaderName = "Idempotency-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var http = context.HttpContext;
        var key = http.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
        {
            return await next(context);
        }

        if (key.Length > 200)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Idempotency-Key is too long (maximum 200).");
        }

        var cancellationToken = http.RequestAborted;
        var requestHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(context.Arguments.Where(a => a is not null && a is not CancellationToken && a is not HttpContext)))));
        var begin = await store.BeginAsync(key, requestHash, cancellationToken);
        switch (begin.Outcome)
        {
            case IdempotencyOutcome.Replay:
                var stored = begin.Response!;
                http.Response.Headers["Idempotent-Replayed"] = "true";
                return Results.Created(stored.Location, JsonSerializer.Deserialize<JsonElement>(stored.Body));
            case IdempotencyOutcome.Mismatch:
                return Results.Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "Idempotency-Key was used with a different request.");
            case IdempotencyOutcome.InProgress:
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "A request with this Idempotency-Key is still being processed.");
        }

        try
        {
            var result = await next(context);
            if (result is IValueHttpResult { Value: not null } value and IStatusCodeHttpResult { StatusCode: StatusCodes.Status201Created })
            {
                var location = result.GetType().GetProperty("Location")?.GetValue(result) as string;
                await store.CompleteAsync(
                    key,
                    new StoredResponse(StatusCodes.Status201Created, location, JsonSerializer.Serialize(value.Value, value.Value!.GetType())),
                    CancellationToken.None);
            }
            else
            {
                await store.AbandonAsync(key, CancellationToken.None);
            }

            return result;
        }
        catch
        {
            await store.AbandonAsync(key, CancellationToken.None);
            throw;
        }
    }
}
