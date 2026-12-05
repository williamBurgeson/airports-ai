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
        var normalisedCode = code.Trim().ToUpperInvariant();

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

        List<(AirportDto Airport, double Kilometres)> matches;
        int totalCount;

        if (radius is { } radiusInUnit)
        {
            matches = await WithinAsync(query, centre, GeoMath.ToKilometres(radiusInUnit, unit), cancellationToken);
            totalCount = matches.Count;
        }
        else
        {
            totalCount = await query.CountAsync(cancellationToken);
            var needed = Math.Min(page.Skip + page.PageSize, totalCount);
            var searchKilometres = InitialNearestSearchKilometres;

            // Every airport outside the circle is further away than every airport inside it, so
            // once the circle holds enough airports, its nearest are the nearest of all.
            while (true)
            {
                matches = await WithinAsync(query, centre, searchKilometres, cancellationToken);
                if (matches.Count >= needed || searchKilometres >= GeoMath.MaxDistanceKilometres)
                {
                    break;
                }

                searchKilometres = Math.Min(searchKilometres * 2, GeoMath.MaxDistanceKilometres);
            }
        }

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

    private static async Task<List<(AirportDto Airport, double Kilometres)>> WithinAsync(
        IQueryable<AirportDataEntity> query,
        GeoPoint centre,
        double radiusKilometres,
        CancellationToken cancellationToken)
    {
        var candidates = await InBox(query, GeoMath.BoundingBox(centre, radiusKilometres))
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return candidates
            .Select(a => (Airport: a, Kilometres: GeoMath.DistanceKilometres(centre, new GeoPoint(a.Latitude, a.Longitude))))
            .Where(m => m.Kilometres <= radiusKilometres)
            .ToList();
    }

    private static IQueryable<AirportDataEntity> Filter(IQueryable<AirportDataEntity> query, AirportSearchCriteria criteria)
    {
        if (criteria.AirportCodes is { Count: > 0 })
        {
            var codes = criteria.AirportCodes.Select(c => c.Trim().ToUpperInvariant()).ToList();
            query = query.Where(a => codes.Contains(a.Code));
        }

        if (criteria.TerritoryCodes is { Count: > 0 })
        {
            var territoryCodes = criteria.TerritoryCodes.Select(c => c.Trim().ToUpperInvariant()).ToList();
            query = query.Where(a => territoryCodes.Contains(a.TerritoryCode));
        }

        if (criteria.ContinentCodes is { Count: > 0 })
        {
            var continentCodes = criteria.ContinentCodes.Select(c => c.Trim().ToUpperInvariant()).ToList();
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

    // A box that crosses the 180° meridian is tested as its two halves.
    private static IQueryable<AirportDataEntity> InBox(IQueryable<AirportDataEntity> query, GeoBox box)
    {
        var pieces = box.SplitAtAntimeridian();
        var (minLatitude, maxLatitude) = (box.MinLatitude, box.MaxLatitude);
        var (minLongitude1, maxLongitude1) = (pieces[0].MinLongitude, pieces[0].MaxLongitude);
        var (minLongitude2, maxLongitude2) = pieces.Count > 1
            ? (pieces[1].MinLongitude, pieces[1].MaxLongitude)
            : (minLongitude1, maxLongitude1);

        return query.Where(a =>
            a.Latitude >= minLatitude && a.Latitude <= maxLatitude &&
            ((a.Longitude >= minLongitude1 && a.Longitude <= maxLongitude1) ||
             (a.Longitude >= minLongitude2 && a.Longitude <= maxLongitude2)));
    }

    private static IOrderedQueryable<AirportDataEntity> Sort(
        IQueryable<AirportDataEntity> query,
        IReadOnlyList<SortKey<AirportSortField>>? sort)
    {
        IOrderedQueryable<AirportDataEntity>? sorted = null;

        foreach (var key in sort ?? [])
        {
            sorted = key.Field switch
            {
                AirportSortField.Code => query.SortBy(sorted, a => a.Code, key.Direction),
                AirportSortField.Name => query.SortBy(sorted, a => a.Name, key.Direction),
                AirportSortField.City => query.SortBy(sorted, a => a.City, key.Direction),
                AirportSortField.TerritoryCode => query.SortBy(sorted, a => a.TerritoryCode, key.Direction),
                AirportSortField.TerritoryName => query.SortBy(sorted, a => a.Territory.Name, key.Direction),
                AirportSortField.Latitude => query.SortBy(sorted, a => a.Latitude, key.Direction),
                AirportSortField.Longitude => query.SortBy(sorted, a => a.Longitude, key.Direction),
                _ => throw new ArgumentOutOfRangeException(nameof(sort), key.Field, "Unknown airport sort field."),
            };
        }

        // Code then id last, so airports that tie on every requested key keep a stable order
        // from page to page.
        return query.SortBy(sorted, a => a.Code, SortDirection.Ascending).ThenBy(a => a.Id);
    }
}
