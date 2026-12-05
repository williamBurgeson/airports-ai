namespace AirportsAi.Application.ReadRepositories;

/// <summary>
/// Filters for a territory search. Each one left null or empty does not filter. Values within one
/// list are alternatives; different filters must all match.
/// </summary>
public sealed record TerritorySearchCriteria
{
    public static readonly TerritorySearchCriteria None = new();

    public IReadOnlyList<string>? TerritoryCodes { get; init; }

    public IReadOnlyList<string>? ContinentCodes { get; init; }

    public string? ParentTerritoryCode { get; init; }

    /// <summary>
    /// Matches part of the territory's name, ignoring case and accents.
    /// </summary>
    public string? NameContains { get; init; }
}
