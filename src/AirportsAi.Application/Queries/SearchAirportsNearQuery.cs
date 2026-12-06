using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Domain.Geography;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

/// <summary>
/// Airports nearest the centre first. With a radius, only airports within it; without one, the
/// nearest of all airports matching the criteria.
/// </summary>
public sealed record SearchAirportsNearQuery(
    GeoPoint Centre,
    double? Radius,
    DistanceUnit Unit,
    AirportSearchCriteria Criteria,
    PageRequest? Page = null) : IRequest<Result<PagedResult<AirportWithDistanceDto>>>;
