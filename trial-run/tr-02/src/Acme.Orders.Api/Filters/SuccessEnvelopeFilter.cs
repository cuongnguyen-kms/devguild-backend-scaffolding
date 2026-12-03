namespace Acme.Orders.Api.Filters;

/// <summary>Wraps every JSON success body in the standard envelope. Skips 204, 304 and results without a value.</summary>
public sealed class SuccessEnvelopeFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var result = await next(context);
        if (result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 and not 204 } and IValueHttpResult { Value: { } value } and IResult inner)
        {
            return new EnvelopeResult(inner, value);
        }

        return result;
    }
}
