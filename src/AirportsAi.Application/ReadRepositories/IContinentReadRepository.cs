using AirportsAi.Application.Paging;
using AirportsAi.Application.Sorting;
using AirportsAi.Domain.Geography;

namespace AirportsAi.Application.ReadRepositories;

public interface IContinentReadRepository
{
    Task<ContinentDto?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// All continents. Without sort keys, continents are sorted by code.
    /// </summary>
    Task<PagedResult<ContinentDto>> GetAllAsync(
        IReadOnlyList<SortKey<ContinentSortField>>? sort = null,
        PageRequest? page = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Continents whose bounding box overlaps the box, sorted by code.
    /// </summary>
    Task<IReadOnlyList<ContinentDto>> GetIntersectingAsync(GeoBox box, CancellationToken cancellationToken = default);
}
