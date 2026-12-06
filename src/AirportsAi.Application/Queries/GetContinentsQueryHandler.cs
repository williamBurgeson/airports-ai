using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed class GetContinentsQueryHandler(IContinentReadRepository repository)
    : IRequestHandler<GetContinentsQuery, Result<PagedResult<ContinentDto>>>
{
    public async Task<Result<PagedResult<ContinentDto>>> Handle(GetContinentsQuery request, CancellationToken cancellationToken) =>
        Result.Ok(await repository.GetAllAsync(request.Sort, request.Page, cancellationToken));
}
