using AirportsAi.Application.Paging;
using AirportsAi.Application.Sorting;
using AirportsAi.Domain.Geography;

namespace AirportsAi.Application.ReadRepositories;

public interface IAirportReadRepository
{
    /// <summary>
    /// Every airport with the code. Usually one, but the source data has a few shared codes.
    /// </summary>
    Task<IReadOnlyList<AirportDto>> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Airports matching the criteria. Without sort keys, airports are sorted by code.
    /// </summary>
    Task<PagedResult<AirportDto>> SearchAsync(
        AirportSearchCriteria criteria,
        IReadOnlyList<SortKey<AirportSortField>>? sort = null,
        PageRequest? page = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Airports matching the criteria, nearest to the centre first. With a radius, only airports
    /// within it; without one, the nearest of all matching airports.
    /// </summary>
    Task<PagedResult<AirportWithDistanceDto>> SearchNearAsync(
        GeoPoint centre,
        double? radius,
        DistanceUnit unit,
        AirportSearchCriteria criteria,
        PageRequest? page = null,
        CancellationToken cancellationToken = default);
}
