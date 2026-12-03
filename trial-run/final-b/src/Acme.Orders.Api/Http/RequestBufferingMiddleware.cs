namespace Acme.Orders.Api.Http;

public sealed class RequestBufferingMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (HttpMethods.IsPost(context.Request.Method) && context.Request.Headers.ContainsKey("Idempotency-Key"))
        {
            context.Request.EnableBuffering();
        }

        return next(context);
    }
}
