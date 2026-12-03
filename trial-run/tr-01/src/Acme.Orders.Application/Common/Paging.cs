using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace Acme.Orders.Application.Common;

/// <summary>Offset paging request (API08). Default page size 20, maximum 100.</summary>
public sealed record PagedQuery(
    [property: Range(1, int.MaxValue)] int Page = 1,
    [property: Range(1, 100)] int PageSize = 20,
    string? Sort = null);

/// <summary>Shape of a paged result that the Api wraps in the success envelope.</summary>
public interface IPagedResult
{
    IEnumerable Items { get; }

    int Page { get; }

    int PageSize { get; }

    long TotalCount { get; }
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount) : IPagedResult
{
    IEnumerable IPagedResult.Items => Items;

    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new PagedResult<TOut>(Items.Select(map).ToList(), Page, PageSize, TotalCount);
    }
}
