using AirportsAi.Domain.Geography;

namespace AirportsAi.Application.ReadRepositories;

public sealed record AirportWithDistanceDto(AirportDto Airport, double Distance, DistanceUnit Unit);
