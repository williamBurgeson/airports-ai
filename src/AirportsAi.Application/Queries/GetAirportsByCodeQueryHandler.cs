using AirportsAi.Application.ReadRepositories;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed class GetAirportsByCodeQueryHandler(IAirportReadRepository repository)
    : IRequestHandler<GetAirportsByCodeQuery, Result<IReadOnlyList<AirportDto>>>
{
    public async Task<Result<IReadOnlyList<AirportDto>>> Handle(GetAirportsByCodeQuery request, CancellationToken cancellationToken) =>
        Result.Ok(await repository.GetByCodeAsync(request.Code, cancellationToken));
}
