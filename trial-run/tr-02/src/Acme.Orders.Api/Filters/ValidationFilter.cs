using FluentValidation;

namespace Acme.Orders.Api.Filters;

/// <summary>Validates the argument of type <typeparamref name="T"/> before the handler runs. A failure becomes a 400 with errors per field.</summary>
public sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var argument = context.Arguments.OfType<T>().FirstOrDefault();
        if (argument is not null)
        {
            await validator.ValidateAndThrowAsync(argument, context.HttpContext.RequestAborted);
        }

        return await next(context);
    }
}
