using AirportsAi.Application.Queries;
using AirportsAi.Domain.Geography;
using FluentResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AirportsAi.Presentation.Requests;

/// <summary>
/// Query string for <c>GET /api/airports/near</c>: the centre, an optional radius, and the same
/// filters as an airport search. Results come nearest first, so there is no sort parameter.
/// </summary>
public sealed class AirportNearRequest
{
    [BindRequired]
    [FromQuery(Name = "lat")]
    public double Lat { get; init; }

    [BindRequired]
    [FromQuery(Name = "lon")]
    public double Lon { get; init; }

    /// <summary>
    /// Only airports within this distance. Without it, the nearest airports of all.
    /// </summary>
    public double? Radius { get; init; }

    /// <summary>
    /// kilometres, miles or nauticalMiles. Distances in the response use the same unit.
    /// </summary>
    public DistanceUnit Unit { get; init; } = DistanceUnit.Kilometres;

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

    public string? Name { get; init; }

    public int? PageIndex { get; init; }

    public int? PageSize { get; init; }

    public Result<SearchAirportsNearQuery> ToQuery()
    {
        var filters = new AirportSearchRequest
        {
            Codes = Codes,
            Territories = Territories,
            Continents = Continents,
            MinLat = MinLat,
            MaxLat = MaxLat,
            MinLon = MinLon,
            MaxLon = MaxLon,
            Name = Name,
        };

        var criteria = filters.Criteria();
        if (criteria.IsFailed)
        {
            return criteria.ToResult<SearchAirportsNearQuery>();
        }

        return new SearchAirportsNearQuery(
            new GeoPoint(Lat, Lon), Radius, Unit, criteria.Value, RequestParts.Page(PageIndex, PageSize));
    }
}
