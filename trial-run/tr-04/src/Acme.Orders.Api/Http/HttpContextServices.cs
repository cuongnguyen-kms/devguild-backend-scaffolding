using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Http;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string Id => accessor.HttpContext?.User.FindFirst("sub")?.Value ?? "system";
}

internal sealed class HttpCorrelationContext(IHttpContextAccessor accessor) : ICorrelationContext
{
    public string? CorrelationId => accessor.HttpContext?.Items[CorrelationMiddleware.Header] as string;
}
