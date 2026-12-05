using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed class SearchTerritoriesQueryHandler(ITerritoryReadRepository repository)
    : IRequestHandler<SearchTerritoriesQuery, Result<PagedResult<TerritoryDto>>>
{
    public async Task<Result<PagedResult<TerritoryDto>>> Handle(SearchTerritoriesQuery request, CancellationToken cancellationToken) =>
        Result.Ok(await repository.SearchAsync(request.Criteria, request.Sort, request.Page, cancellationToken));
}
