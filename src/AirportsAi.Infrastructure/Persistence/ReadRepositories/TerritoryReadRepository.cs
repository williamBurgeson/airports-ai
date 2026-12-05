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
        var normalisedCode = code.Trim().ToUpperInvariant();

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
            var codes = criteria.TerritoryCodes.Select(c => c.Trim().ToUpperInvariant()).ToList();
            query = query.Where(t => codes.Contains(t.Code));
        }

        if (criteria.ContinentCodes is { Count: > 0 })
        {
            var continentCodes = criteria.ContinentCodes.Select(c => c.Trim().ToUpperInvariant()).ToList();
            query = query.Where(t => t.TerritoryContinents.Any(tc => continentCodes.Contains(tc.ContinentCode)));
        }

        if (!string.IsNullOrWhiteSpace(criteria.ParentTerritoryCode))
        {
            var parentCode = criteria.ParentTerritoryCode.Trim().ToUpperInvariant();
            query = query.Where(t => t.ParentTerritoryCode == parentCode);
        }

        if (!string.IsNullOrWhiteSpace(criteria.NameContains))
        {
            var searchName = SearchText.Normalise(criteria.NameContains);
            query = query.Where(t => t.SearchName.Contains(searchName));
        }

        return query;
    }

    private static IOrderedQueryable<TerritoryDataEntity> Sort(
        IQueryable<TerritoryDataEntity> query,
        IReadOnlyList<SortKey<TerritorySortField>>? sort)
    {
        IOrderedQueryable<TerritoryDataEntity>? sorted = null;

        foreach (var key in sort ?? [])
        {
            sorted = key.Field switch
            {
                TerritorySortField.Code => query.SortBy(sorted, t => t.Code, key.Direction),
                TerritorySortField.Name => query.SortBy(sorted, t => t.Name, key.Direction),
                _ => throw new ArgumentOutOfRangeException(nameof(sort), key.Field, "Unknown territory sort field."),
            };
        }

        // Code last, so territories that tie on every requested key keep a stable order.
        return query.SortBy(sorted, t => t.Code, SortDirection.Ascending);
    }
}
