using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Application.Common;

public sealed record PagedQuery(
    [property: Range(1, int.MaxValue)] int Page = 1,
    [property: Range(1, 100)] int PageSize = 20,
    string? Sort = null);

public interface IPagedResult
{
    int Page { get; }

    int PageSize { get; }

    int TotalCount { get; }

    IEnumerable<object> ItemsAsObjects { get; }
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount) : IPagedResult
{
    public IEnumerable<object> ItemsAsObjects => Items.Cast<object>();
}
