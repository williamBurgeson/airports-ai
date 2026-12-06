using AirportsAi.Domain.Geography;

namespace AirportsAi.Application.ReadRepositories;

/// <summary>
/// Filters for an airport search. Each one left null or empty does not filter. Values within one
/// list are alternatives (FI or SE); different filters must all match (in FI and inside the box).
/// </summary>
public sealed record AirportSearchCriteria
{
    public static readonly AirportSearchCriteria None = new();

    public IReadOnlyList<string>? AirportCodes { get; init; }

    public IReadOnlyList<string>? TerritoryCodes { get; init; }

    /// <summary>
    /// Matches airports whose territory lies in any of these continents.
    /// </summary>
    public IReadOnlyList<string>? ContinentCodes { get; init; }

    public GeoBox? Box { get; init; }

    /// <summary>
    /// Matches part of the airport's name or city, ignoring case and accents.
    /// </summary>
    public string? NameContains { get; init; }
}
