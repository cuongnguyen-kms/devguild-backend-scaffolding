using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Http;

public sealed class SuccessEnvelopeFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var result = await next(context);
        if (HttpMethods.IsHead(context.HttpContext.Request.Method))
        {
            return result;
        }

        if (result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 and not 204 } and IValueHttpResult { Value: { } value } and IResult inner)
        {
            var valueType = value.GetType();
            if (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(PagedResult<>))
            {
                var items = valueType.GetProperty(nameof(PagedResult<object>.Items))!.GetValue(value)!;
                var paging = new Dictionary<string, object?>
                {
                    ["page"] = valueType.GetProperty(nameof(PagedResult<object>.Page))!.GetValue(value),
                    ["pageSize"] = valueType.GetProperty(nameof(PagedResult<object>.PageSize))!.GetValue(value),
                    ["totalCount"] = valueType.GetProperty(nameof(PagedResult<object>.TotalCount))!.GetValue(value),
                };
                return new EnvelopeResult(inner, items, paging);
            }

            return new EnvelopeResult(inner, value);
        }

        return result;
    }
}
