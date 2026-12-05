using AirportsAi.Domain.Geography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AirportsAi.Presentation.Requests;

/// <summary>
/// A latitude/longitude box from the query string. A minLon greater than maxLon crosses the 180°
/// meridian.
/// </summary>
public sealed class BoxRequest
{
    [BindRequired]
    [FromQuery(Name = "minLat")]
    public double MinLat { get; init; }

    [BindRequired]
    [FromQuery(Name = "maxLat")]
    public double MaxLat { get; init; }

    [BindRequired]
    [FromQuery(Name = "minLon")]
    public double MinLon { get; init; }

    [BindRequired]
    [FromQuery(Name = "maxLon")]
    public double MaxLon { get; init; }

    public GeoBox ToBox() => new(MinLat, MaxLat, MinLon, MaxLon);
}
