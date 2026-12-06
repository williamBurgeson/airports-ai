namespace AirportsAi.Client.Chat;

/// <summary>
/// An airport the AI found while answering, as a card shows it: code, name and where it is, and its
/// distance when the AI measured one.
/// </summary>
public sealed record AirportCard(
    string Code,
    string Name,
    string? City,
    string? Territory,
    double? Distance = null,
    string? DistanceUnit = null)
{
    /// <summary>
    /// The city and territory, when known: for example "London, United Kingdom".
    /// </summary>
    public string Place => string.Join(", ", new[] { City, Territory }.Where(part => !string.IsNullOrWhiteSpace(part)));

    /// <summary>
    /// The distance to one decimal place with its unit, for example "7.8 miles"; empty when not measured.
    /// </summary>
    public string DistanceText => Distance is { } distance ? $"{distance:0.0} {UnitText(DistanceUnit)}" : "";

    private static string UnitText(string? unit) => unit switch
    {
        "kilometres" => "km",
        "nauticalMiles" => "nmi",
        null => "",
        _ => unit,
    };
}
