using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed class SearchAirportsQueryHandler(IAirportReadRepository repository)
    : IRequestHandler<SearchAirportsQuery, Result<PagedResult<AirportDto>>>
{
    public async Task<Result<PagedResult<AirportDto>>> Handle(SearchAirportsQuery request, CancellationToken cancellationToken) =>
        Result.Ok(await repository.SearchAsync(request.Criteria, request.Sort, request.Page, cancellationToken));
}
