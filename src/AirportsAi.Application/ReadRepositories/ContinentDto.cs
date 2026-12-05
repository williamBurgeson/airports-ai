namespace AirportsAi.Application.ReadRepositories;

/// <summary>
/// A continent with the bounding box of its territories, in decimal degrees.
/// </summary>
public sealed record ContinentDto(
    string Code,
    string Name,
    double MinLatitude,
    double MaxLatitude,
    double MinLongitude,
    double MaxLongitude);
