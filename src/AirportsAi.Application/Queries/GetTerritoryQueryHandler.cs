using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed class GetTerritoryQueryHandler(ITerritoryReadRepository repository)
    : IRequestHandler<GetTerritoryQuery, Result<TerritoryDto?>>
{
    public async Task<Result<TerritoryDto?>> Handle(GetTerritoryQuery request, CancellationToken cancellationToken) =>
        Result.Ok(await repository.GetByCodeAsync(request.Code, cancellationToken));
}
