using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Http;

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string Id => accessor.HttpContext?.User.FindFirst("sub")?.Value ?? "system";
}
