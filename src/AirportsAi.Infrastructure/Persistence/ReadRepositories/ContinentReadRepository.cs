using System.Linq.Expressions;
using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AirportsAi.Domain.Geography;
using AirportsAi.Infrastructure.Persistence.DataEntities;
using Microsoft.EntityFrameworkCore;

namespace AirportsAi.Infrastructure.Persistence.ReadRepositories;

public class ContinentReadRepository(ReferenceDataContext context) : IContinentReadRepository
{
    private static readonly Expression<Func<ContinentDataEntity, ContinentDto>> ToDto = c => new ContinentDto(
        c.Code,
        c.Name,
        c.MinLatitude,
        c.MaxLatitude,
        c.MinLongitude,
        c.MaxLongitude);

    public async Task<ContinentDto?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalisedCode = code.Trim().ToUpperInvariant();

        return await context.Continents
            .AsNoTracking()
            .Where(c => c.Code == normalisedCode)
            .Select(ToDto)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<ContinentDto>> GetAllAsync(
        IReadOnlyList<SortKey<ContinentSortField>>? sort = null,
        PageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        page ??= PageRequest.Default;
        var query = context.Continents.AsNoTracking();

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await Sort(query, sort)
            .Page(page)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<ContinentDto>(items, totalCount, page.PageIndex, page.PageSize);
    }

    // The stored continent boxes do not cross the 180° meridian; the search box may, so it is
    // tested as its two halves.
    public async Task<IReadOnlyList<ContinentDto>> GetIntersectingAsync(GeoBox box, CancellationToken cancellationToken = default)
    {
        var pieces = box.SplitAtAntimeridian();
        var (minLatitude, maxLatitude) = (box.MinLatitude, box.MaxLatitude);
        var (minLongitude1, maxLongitude1) = (pieces[0].MinLongitude, pieces[0].MaxLongitude);
        var (minLongitude2, maxLongitude2) = pieces.Count > 1
            ? (pieces[1].MinLongitude, pieces[1].MaxLongitude)
            : (minLongitude1, maxLongitude1);

        return await context.Continents
            .AsNoTracking()
            .Where(c =>
                c.MinLatitude <= maxLatitude && c.MaxLatitude >= minLatitude &&
                ((c.MinLongitude <= maxLongitude1 && c.MaxLongitude >= minLongitude1) ||
                 (c.MinLongitude <= maxLongitude2 && c.MaxLongitude >= minLongitude2)))
            .OrderBy(c => c.Code)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    private static IOrderedQueryable<ContinentDataEntity> Sort(
        IQueryable<ContinentDataEntity> query,
        IReadOnlyList<SortKey<ContinentSortField>>? sort)
    {
        IOrderedQueryable<ContinentDataEntity>? sorted = null;

        foreach (var key in sort ?? [])
        {
            sorted = key.Field switch
            {
                ContinentSortField.Code => query.SortBy(sorted, c => c.Code, key.Direction),
                ContinentSortField.Name => query.SortBy(sorted, c => c.Name, key.Direction),
                _ => throw new ArgumentOutOfRangeException(nameof(sort), key.Field, "Unknown continent sort field."),
            };
        }

        return query.SortBy(sorted, c => c.Code, SortDirection.Ascending);
    }
}
