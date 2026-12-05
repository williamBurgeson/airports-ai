using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

/// <summary>
/// The continent with the code, or null if there is none: absence is an answer, not an error.
/// </summary>
public sealed record GetContinentQuery(string Code) : IRequest<Result<ContinentDto?>>;
