using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using FluentResults;
using MediatR;

namespace AirportsAi.Application.Queries;

public sealed record SearchTerritoriesQuery(
    TerritorySearchCriteria Criteria,
    IReadOnlyList<SortKey<TerritorySortField>>? Sort = null,
    PageRequest? Page = null) : IRequest<Result<PagedResult<TerritoryDto>>>;
