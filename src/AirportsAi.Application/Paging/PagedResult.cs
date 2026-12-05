namespace AirportsAi.Application.Paging;

/// <summary>
/// One page of results. <see cref="TotalCount"/> counts every match, not just this page.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int PageIndex, int PageSize)
{
    public int PageNumber => PageIndex + 1;

    public int TotalPages => PageSize == 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}
