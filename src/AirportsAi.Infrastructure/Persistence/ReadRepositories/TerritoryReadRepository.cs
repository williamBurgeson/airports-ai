using System.Linq.Expressions;
using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AirportsAi.Infrastructure.Persistence.DataEntities;
using Microsoft.EntityFrameworkCore;

namespace AirportsAi.Infrastructure.Persistence.ReadRepositories;

public class TerritoryReadRepository(ReferenceDataContext context) : ITerritoryReadRepository
{
    private static readonly Expression<Func<TerritoryDataEntity, TerritoryDto>> ToDto = t => new TerritoryDto(
        t.Code,
        t.Name,
        t.ParentTerritoryCode,
        t.TerritoryContinents.OrderBy(tc => tc.ContinentCode).Select(tc => tc.ContinentCode).ToList());

    public async Task<TerritoryDto?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalisedCode = CodeText.Normalise(code);

        return await context.Territories
            .AsNoTracking()
            .Where(t => t.Code == normalisedCode)
            .Select(ToDto)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<TerritoryDto>> SearchAsync(
        TerritorySearchCriteria criteria,
        IReadOnlyList<SortKey<TerritorySortField>>? sort = null,
        PageRequest? page = null,
        CancellationToken cancellationToken = default)
    {
        page ??= PageRequest.Default;
        var query = Filter(context.Territories.AsNoTracking(), criteria);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await Sort(query, sort)
            .Page(page)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<TerritoryDto>(items, totalCount, page.PageIndex, page.PageSize);
    }

    private static IQueryable<TerritoryDataEntity> Filter(IQueryable<TerritoryDataEntity> query, TerritorySearchCriteria criteria)
    {
        if (criteria.TerritoryCodes is { Count: > 0 })
        {
            var codes = CodeText.Normalise(criteria.TerritoryCodes);
            query = query.Where(t => codes.Contains(t.Code));
        }

        if (criteria.ContinentCodes is { Count: > 0 })
        {
            var continentCodes = CodeText.Normalise(criteria.ContinentCodes);
            query = query.Where(t => t.TerritoryContinents.Any(tc => continentCodes.Contains(tc.ContinentCode)));
        }

        if (!string.IsNullOrWhiteSpace(criteria.ParentTerritoryCode))
        {
            var parentCode = CodeText.Normalise(criteria.ParentTerritoryCode);
            query = query.Where(t => t.ParentTerritoryCode == parentCode);
        }

        if (!string.IsNullOrWhiteSpace(criteria.NameContains))
        {
            var searchName = SearchText.Normalise(criteria.NameContains);
            query = query.Where(t => t.SearchName.Contains(searchName));
        }

        return query;
    }

    // Code last, so territories that tie on every requested key keep a stable order.
    private static IOrderedQueryable<TerritoryDataEntity> Sort(
        IQueryable<TerritoryDataEntity> query,
        IReadOnlyList<SortKey<TerritorySortField>>? sort) =>
        query.SortBy(query.SortByKeys(sort, SortByKey), t => t.Code, SortDirection.Ascending);

    private static IOrderedQueryable<TerritoryDataEntity> SortByKey(
        IQueryable<TerritoryDataEntity> query,
        IOrderedQueryable<TerritoryDataEntity>? sorted,
        SortKey<TerritorySortField> key) =>
        key.Field switch
        {
            TerritorySortField.Code => query.SortBy(sorted, t => t.Code, key.Direction),
            TerritorySortField.Name => query.SortBy(sorted, t => t.Name, key.Direction),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key.Field, "Unknown territory sort field."),
        };
}
