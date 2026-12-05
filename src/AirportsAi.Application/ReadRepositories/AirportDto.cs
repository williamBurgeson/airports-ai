namespace AirportsAi.Application.ReadRepositories;

/// <summary>
/// An airport. <see cref="Id"/> tells apart the few airports that share a code in the source data.
/// </summary>
public sealed record AirportDto(
    int Id,
    string Code,
    string Name,
    string City,
    string TerritoryCode,
    string TerritoryName,
    double Latitude,
    double Longitude);
