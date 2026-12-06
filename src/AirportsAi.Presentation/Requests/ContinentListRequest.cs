using AirportsAi.Application.Queries;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Presentation.Sorting;
using FluentResults;

namespace AirportsAi.Presentation.Requests;

/// <summary>
/// Query string for <c>GET /api/continents</c>.
/// </summary>
public sealed class ContinentListRequest
{
    /// <summary>
    /// Fields to sort by, for example <c>-name</c>.
    /// </summary>
    public string? Sort { get; init; }

    public int? PageIndex { get; init; }

    public int? PageSize { get; init; }

    public Result<GetContinentsQuery> ToQuery()
    {
        var sort = SortParser.Parse<ContinentSortField>(Sort);
        if (sort.IsFailed)
        {
            return sort.ToResult<GetContinentsQuery>();
        }

        return new GetContinentsQuery(sort.Value, RequestParts.Page(PageIndex, PageSize));
    }
}
