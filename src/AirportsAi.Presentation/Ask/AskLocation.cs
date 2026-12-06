using System.ComponentModel.DataAnnotations;

namespace AirportsAi.Presentation.Ask;

public sealed record AskLocation(
    [Range(-90, 90)] double Latitude,
    [Range(-180, 180)] double Longitude);
