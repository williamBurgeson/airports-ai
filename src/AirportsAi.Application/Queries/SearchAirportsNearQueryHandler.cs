using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed class SearchAirportsNearQueryHandler(IAirportReadRepository repository)
    : IRequestHandler<SearchAirportsNearQuery, Result<PagedResult<AirportWithDistanceDto>>>
{
    public async Task<Result<PagedResult<AirportWithDistanceDto>>> Handle(SearchAirportsNearQuery request, CancellationToken cancellationToken) =>
        Result.Ok(await repository.SearchNearAsync(
            request.Centre, request.Radius, request.Unit, request.Criteria, request.Page, cancellationToken));
}
