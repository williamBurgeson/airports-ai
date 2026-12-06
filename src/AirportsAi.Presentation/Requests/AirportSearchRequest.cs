using AirportsAi.Application.Queries;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Presentation.Sorting;
using FluentResults;
using Microsoft.AspNetCore.Mvc;

namespace AirportsAi.Presentation.Requests;

/// <summary>
/// Query string for <c>GET /api/airports</c>. Lists repeat the parameter:
/// <c>?territory=FI&amp;territory=SE</c>.
/// </summary>
public sealed class AirportSearchRequest
{
    [FromQuery(Name = "code")]
    public string[]? Codes { get; init; }

    [FromQuery(Name = "territory")]
    public string[]? Territories { get; init; }

    [FromQuery(Name = "continent")]
    public string[]? Continents { get; init; }

    public double? MinLat { get; init; }

    public double? MaxLat { get; init; }

    public double? MinLon { get; init; }

    public double? MaxLon { get; init; }

    /// <summary>
    /// Part of the airport's name or city, ignoring case and accents.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Fields to sort by, for example <c>territoryName,-name</c>.
    /// </summary>
    public string? Sort { get; init; }

    public int? PageIndex { get; init; }

    public int? PageSize { get; init; }

    public Result<SearchAirportsQuery> ToQuery()
    {
        var criteria = Criteria();
        if (criteria.IsFailed)
        {
            return criteria.ToResult<SearchAirportsQuery>();
        }

        var sort = SortParser.Parse<AirportSortField>(Sort);
        if (sort.IsFailed)
        {
            return sort.ToResult<SearchAirportsQuery>();
        }

        return new SearchAirportsQuery(criteria.Value, sort.Value, RequestParts.Page(PageIndex, PageSize));
    }

    internal Result<AirportSearchCriteria> Criteria()
    {
        var box = RequestParts.Box(MinLat, MaxLat, MinLon, MaxLon);
        if (box.IsFailed)
        {
            return box.ToResult<AirportSearchCriteria>();
        }

        return new AirportSearchCriteria
        {
            AirportCodes = RequestParts.List(Codes),
            TerritoryCodes = RequestParts.List(Territories),
            ContinentCodes = RequestParts.List(Continents),
            Box = box.Value,
            NameContains = Name,
        };
    }
}
