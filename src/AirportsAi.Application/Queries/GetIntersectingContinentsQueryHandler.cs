using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed class GetIntersectingContinentsQueryHandler(IContinentReadRepository repository)
    : IRequestHandler<GetIntersectingContinentsQuery, Result<IReadOnlyList<ContinentDto>>>
{
    public async Task<Result<IReadOnlyList<ContinentDto>>> Handle(GetIntersectingContinentsQuery request, CancellationToken cancellationToken) =>
        Result.Ok(await repository.GetIntersectingAsync(request.Box, cancellationToken));
}
