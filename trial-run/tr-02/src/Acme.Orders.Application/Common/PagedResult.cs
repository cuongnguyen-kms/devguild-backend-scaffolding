namespace Acme.Orders.Application.Common;

/// <summary>Non-generic view of a page, used by the Api to build the response metadata.</summary>
public interface IPagedResult
{
    int Page { get; }

    int PageSize { get; }

    long TotalCount { get; }

    IEnumerable<object> ItemsAsObjects { get; }
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount) : IPagedResult
{
    public IEnumerable<object> ItemsAsObjects => Items.Cast<object>();
}
