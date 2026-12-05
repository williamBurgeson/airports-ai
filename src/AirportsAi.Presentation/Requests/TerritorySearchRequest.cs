using AirportsAi.Application.Queries;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Presentation.Sorting;
using FluentResults;
using Microsoft.AspNetCore.Mvc;

namespace AirportsAi.Presentation.Requests;

/// <summary>
/// Query string for <c>GET /api/territories</c>.
/// </summary>
public sealed class TerritorySearchRequest
{
    [FromQuery(Name = "code")]
    public string[]? Codes { get; init; }

    [FromQuery(Name = "continent")]
    public string[]? Continents { get; init; }

    /// <summary>
    /// The code of the territory these belong to, for example UK.
    /// </summary>
    public string? Parent { get; init; }

    /// <summary>
    /// Part of the territory's name, ignoring case and accents.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Fields to sort by, for example <c>name</c> or <c>-code</c>.
    /// </summary>
    public string? Sort { get; init; }

    public int? PageIndex { get; init; }

    public int? PageSize { get; init; }

    public Result<SearchTerritoriesQuery> ToQuery()
    {
        var sort = SortParser.Parse<TerritorySortField>(Sort);
        if (sort.IsFailed)
        {
            return sort.ToResult<SearchTerritoriesQuery>();
        }

        var criteria = new TerritorySearchCriteria
        {
            TerritoryCodes = RequestParts.List(Codes),
            ContinentCodes = RequestParts.List(Continents),
            ParentTerritoryCode = Parent,
            NameContains = Name,
        };

        return new SearchTerritoriesQuery(criteria, sort.Value, RequestParts.Page(PageIndex, PageSize));
    }
}
