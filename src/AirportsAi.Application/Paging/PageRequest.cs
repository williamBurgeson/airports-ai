namespace AirportsAi.Application.Paging;

/// <summary>
/// Which page of results to return. <see cref="PageIndex"/> counts from 0.
/// </summary>
public sealed record PageRequest(int PageIndex = 0, int PageSize = PageRequest.DefaultPageSize)
{
    public const int DefaultPageSize = 50;

    public const int MaxPageSize = 500;

    public static readonly PageRequest Default = new();

    public int PageNumber => PageIndex + 1;

    public int Skip => PageIndex * PageSize;
}
