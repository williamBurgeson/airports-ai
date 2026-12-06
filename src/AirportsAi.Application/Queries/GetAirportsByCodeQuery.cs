using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

/// <summary>
/// Every airport with the code; usually one, but the source data has a few shared codes. An
/// unknown code gives an empty list: absence is an answer, not an error.
/// </summary>
public sealed record GetAirportsByCodeQuery(string Code) : IRequest<Result<IReadOnlyList<AirportDto>>>;
