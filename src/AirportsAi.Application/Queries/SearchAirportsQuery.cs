using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed record SearchAirportsQuery(
    AirportSearchCriteria Criteria,
    IReadOnlyList<SortKey<AirportSortField>>? Sort = null,
    PageRequest? Page = null) : IRequest<Result<PagedResult<AirportDto>>>;
