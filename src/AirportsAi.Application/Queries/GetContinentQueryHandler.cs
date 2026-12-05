using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed class GetContinentQueryHandler(IContinentReadRepository repository)
    : IRequestHandler<GetContinentQuery, Result<ContinentDto?>>
{
    public async Task<Result<ContinentDto?>> Handle(GetContinentQuery request, CancellationToken cancellationToken) =>
        Result.Ok(await repository.GetByCodeAsync(request.Code, cancellationToken));
}
