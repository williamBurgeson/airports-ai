using System.Linq.Expressions;
using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AirportsAi.Domain.Geography;
using AirportsAi.Infrastructure.Persistence.DataEntities;
using Microsoft.EntityFrameworkCore;

namespace AirportsAi.Infrastructure.Persistence.ReadRepositories;

public class AirportReadRepository(ReferenceDataContext context) : IAirportReadRepository
{
    // The first radius tried when looking for the nearest airports without a radius; it doubles
    // until enough airports are found.
    private const double InitialNearestSearchKilometres = 250;

    private static readonly Expression<Func<AirportDataEntity, AirportDto>> ToDto = a => new AirportDto(
        a.Id,
        a.Code,
        a.Name,
        a.City,
        a.TerritoryCode,
        a.Territory.Name,
        a.Latitude,
        a.Longitude);

    public async Task<IReadOnlyList<AirportDto>> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalisedCode = CodeText.Normalise(code);

        return await context.Airports
            .AsNoTracking()
            .Where(a => a.Code == normalisedCode)
            .OrderBy(a => a.Id)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<AirportDto>> SearchAsync(
        AirportSearchCriteria criteria,
        IReadOnlyList<SortKey<AirportSortField>>? sort = null,
        PageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        page ??= PageRequest.Default;
        var query = Filter(context.Airports.AsNoTracking(), criteria);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await Sort(query, sort)
            .Page(page)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<AirportDto>(items, totalCount, page.PageIndex, page.PageSize);
    }

    // The database narrows the airports to a box around the centre, using the latitude/longitude
    // index; exact distances are then worked out in memory on what is left. On SQL Server the
    // geography type with a spatial index could do both steps in the database.
    public async Task<PagedResult<AirportWithDistanceDto>> SearchNearAsync(
        GeoPoint centre,
        double? radius,
        DistanceUnit unit,
        AirportSearchCriteria criteria,
        PageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        page ??= PageRequest.Default;
        var query = Filter(context.Airports.AsNoTracking(), criteria);

        var (matches, totalCount) = radius is { } radiusInUnit
            ? await WithinRadiusAsync(query, centre, GeoMath.ToKilometres(radiusInUnit, unit), cancellationToken)
            : await NearestAsync(query, centre, page.Skip + page.PageSize, cancellationToken);

        var items = matches
            .OrderBy(m => m.Kilometres)
            .ThenBy(m => m.Airport.Code, StringComparer.Ordinal)
            .ThenBy(m => m.Airport.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(m => new AirportWithDistanceDto(m.Airport, GeoMath.FromKilometres(m.Kilometres, unit), unit))
            .ToList();

        return new PagedResult<AirportWithDistanceDto>(items, totalCount, page.PageIndex, page.PageSize);
    }

    private static async Task<(List<AirportDistance> Matches, int TotalCount)> WithinRadiusAsync(
        IQueryable<AirportDataEntity> query,
        GeoPoint centre,
        double radiusKilometres,
        CancellationToken cancellationToken)
    {
        var matches = await WithinAsync(query, centre, radiusKilometres, cancellationToken);
        return (matches, matches.Count);
    }

    // Every airport outside the circle is further away than every airport inside it, so once the
    // circle holds enough airports, its nearest are the nearest of all.
    private static async Task<(List<AirportDistance> Matches, int TotalCount)> NearestAsync(
        IQueryable<AirportDataEntity> query,
        GeoPoint centre,
        int needed,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        needed = Math.Min(needed, totalCount);
        var searchKilometres = InitialNearestSearchKilometres;

        while (true)
        {
            var matches = await WithinAsync(query, centre, searchKilometres, cancellationToken);
            if (matches.Count >= needed || searchKilometres >= GeoMath.MaxDistanceKilometres)
            {
                return (matches, totalCount);
            }

            searchKilometres = Math.Min(searchKilometres * 2, GeoMath.MaxDistanceKilometres);
        }
    }

    private static async Task<List<AirportDistance>> WithinAsync(
        IQueryable<AirportDataEntity> query,
        GeoPoint centre,
        double radiusKilometres,
        CancellationToken cancellationToken)
    {
        var candidates = await InBox(query, GeoMath.BoundingBox(centre, radiusKilometres))
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return candidates
            .Select(a => new AirportDistance(a, GeoMath.DistanceKilometres(centre, new GeoPoint(a.Latitude, a.Longitude))))
            .Where(m => m.Kilometres <= radiusKilometres)
            .ToList();
    }

    private static IQueryable<AirportDataEntity> Filter(IQueryable<AirportDataEntity> query, AirportSearchCriteria criteria)
    {
        if (criteria.AirportCodes is { Count: > 0 })
        {
            var codes = CodeText.Normalise(criteria.AirportCodes);
            query = query.Where(a => codes.Contains(a.Code));
        }

        if (criteria.TerritoryCodes is { Count: > 0 })
        {
            var territoryCodes = CodeText.Normalise(criteria.TerritoryCodes);
            query = query.Where(a => territoryCodes.Contains(a.TerritoryCode));
        }

        if (criteria.ContinentCodes is { Count: > 0 })
        {
            var continentCodes = CodeText.Normalise(criteria.ContinentCodes);
            query = query.Where(a => a.Territory.TerritoryContinents.Any(tc => continentCodes.Contains(tc.ContinentCode)));
        }

        if (criteria.Box is { } box)
        {
            query = InBox(query, box);
        }

        if (!string.IsNullOrWhiteSpace(criteria.NameContains))
        {
            var searchName = SearchText.Normalise(criteria.NameContains);
            query = query.Where(a => a.SearchName.Contains(searchName));
        }

        return query;
    }

    private static IQueryable<AirportDataEntity> InBox(IQueryable<AirportDataEntity> query, GeoBox box)
    {
        var bounds = SplitGeoBox.From(box);

        return query.Where(a =>
            a.Latitude >= bounds.MinLatitude && a.Latitude <= bounds.MaxLatitude &&
            ((a.Longitude >= bounds.MinLongitude1 && a.Longitude <= bounds.MaxLongitude1) ||
             (a.Longitude >= bounds.MinLongitude2 && a.Longitude <= bounds.MaxLongitude2)));
    }

    // Code then id last, so airports that tie on every requested key keep a stable order from
    // page to page.
    private static IOrderedQueryable<AirportDataEntity> Sort(
        IQueryable<AirportDataEntity> query,
        IReadOnlyList<SortKey<AirportSortField>>? sort) =>
        query.SortBy(query.SortByKeys(sort, SortByKey), a => a.Code, SortDirection.Ascending)
            .ThenBy(a => a.Id);

    private static IOrderedQueryable<AirportDataEntity> SortByKey(
        IQueryable<AirportDataEntity> query,
        IOrderedQueryable<AirportDataEntity>? sorted,
        SortKey<AirportSortField> key) =>
        key.Field switch
        {
            AirportSortField.Code => query.SortBy(sorted, a => a.Code, key.Direction),
            AirportSortField.Name => query.SortBy(sorted, a => a.Name, key.Direction),
            AirportSortField.City => query.SortBy(sorted, a => a.City, key.Direction),
            AirportSortField.TerritoryCode => query.SortBy(sorted, a => a.TerritoryCode, key.Direction),
            AirportSortField.TerritoryName => query.SortBy(sorted, a => a.Territory.Name, key.Direction),
            AirportSortField.Latitude => query.SortBy(sorted, a => a.Latitude, key.Direction),
            AirportSortField.Longitude => query.SortBy(sorted, a => a.Longitude, key.Direction),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key.Field, "Unknown airport sort field."),
        };

    private sealed record AirportDistance(AirportDto Airport, double Kilometres);
}
