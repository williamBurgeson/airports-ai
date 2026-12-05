using AirportsAi.Application.Paging;
using AirportsAi.Application.Sorting;

namespace AirportsAi.Application.ReadRepositories;

public interface ITerritoryReadRepository
{
    Task<TerritoryDto?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Territories matching the criteria. Without sort keys, territories are sorted by code.
    /// </summary>
    Task<PagedResult<TerritoryDto>> SearchAsync(
        TerritorySearchCriteria criteria,
        IReadOnlyList<SortKey<TerritorySortField>>? sort = null,
        PageRequest? page = null,
        CancellationToken cancellationToken = default);
}
