namespace AirportsAi.Application.ReadRepositories;

/// <summary>
/// A country or territory, with the continents it lies in and, for a dependent territory, the
/// territory it belongs to.
/// </summary>
public sealed record TerritoryDto(
    string Code,
    string Name,
    string? ParentTerritoryCode,
    IReadOnlyList<string> ContinentCodes);
