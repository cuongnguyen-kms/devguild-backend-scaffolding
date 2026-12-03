using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Application.Common;

public sealed record PagedQuery(
    [property: Range(1, int.MaxValue)] int Page = 1,
    [property: Range(1, 100)] int PageSize = 20,
    string? Sort = null);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount);
