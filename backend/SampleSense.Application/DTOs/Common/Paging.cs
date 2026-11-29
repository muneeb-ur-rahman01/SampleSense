using System.ComponentModel.DataAnnotations;

namespace SampleSense.Application.DTOs.Common;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

/// <summary>Bound from the query string: ?page=1&amp;pageSize=25</summary>
public class PageQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 25;

    public int Skip => (Page - 1) * PageSize;
}
