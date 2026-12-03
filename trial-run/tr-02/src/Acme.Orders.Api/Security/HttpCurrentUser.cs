using Acme.Orders.Application.Common;

namespace Acme.Orders.Api.Security;

/// <summary>Reads the user from the <c>sub</c> claim. Without a user (seeder, worker, migration) the ID is <c>system</c>.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string Id => accessor.HttpContext?.User.FindFirst("sub")?.Value ?? "system";
}
