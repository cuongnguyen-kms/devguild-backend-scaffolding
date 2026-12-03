using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Http;

public sealed class SuccessEnvelopeFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var result = await next(context);
        if (HttpMethods.IsHead(context.HttpContext.Request.Method))
        {
            return result;
        }

        if (result is not null and not IResult)
        {
            result = Results.Ok(result);
        }

        if (result is IResult inner
            and IStatusCodeHttpResult { StatusCode: >= 200 and < 300 and not 204 }
            and IValueHttpResult { Value: { } value })
        {
            var valueType = value.GetType();
            if (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(PagedResult<>))
            {
                var meta = new Dictionary<string, object?>
                {
                    ["page"] = valueType.GetProperty(nameof(PagedResult<object>.Page))!.GetValue(value),
                    ["pageSize"] = valueType.GetProperty(nameof(PagedResult<object>.PageSize))!.GetValue(value),
                    ["totalCount"] = valueType.GetProperty(nameof(PagedResult<object>.TotalCount))!.GetValue(value),
                };
                return new EnvelopeResult(inner, valueType.GetProperty(nameof(PagedResult<object>.Items))!.GetValue(value)!, meta);
            }

            return new EnvelopeResult(inner, value);
        }

        return result;
    }
}
