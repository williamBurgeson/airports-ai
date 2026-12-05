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
        var normalisedCode = CodeText.Normalise(code);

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
        var bounds = SplitGeoBox.From(box);

        return await context.Continents
            .AsNoTracking()
            .Where(c =>
                c.MinLatitude <= bounds.MaxLatitude && c.MaxLatitude >= bounds.MinLatitude &&
                ((c.MinLongitude <= bounds.MaxLongitude1 && c.MaxLongitude >= bounds.MinLongitude1) ||
                 (c.MinLongitude <= bounds.MaxLongitude2 && c.MaxLongitude >= bounds.MinLongitude2)))
            .OrderBy(c => c.Code)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    private static IOrderedQueryable<ContinentDataEntity> Sort(
        IQueryable<ContinentDataEntity> query,
        IReadOnlyList<SortKey<ContinentSortField>>? sort) =>
        query.SortBy(query.SortByKeys(sort, SortByKey), c => c.Code, SortDirection.Ascending);

    private static IOrderedQueryable<ContinentDataEntity> SortByKey(
        IQueryable<ContinentDataEntity> query,
        IOrderedQueryable<ContinentDataEntity>? sorted,
        SortKey<ContinentSortField> key) =>
        key.Field switch
        {
            ContinentSortField.Code => query.SortBy(sorted, c => c.Code, key.Direction),
            ContinentSortField.Name => query.SortBy(sorted, c => c.Name, key.Direction),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key.Field, "Unknown continent sort field."),
        };
}
