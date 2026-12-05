using AirportsAi.Application.ReadRepositories;
using AirportsAi.Domain.Geography;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

/// <summary>
/// Continents whose bounding box overlaps the box.
/// </summary>
public sealed record GetIntersectingContinentsQuery(GeoBox Box) : IRequest<Result<IReadOnlyList<ContinentDto>>>;
