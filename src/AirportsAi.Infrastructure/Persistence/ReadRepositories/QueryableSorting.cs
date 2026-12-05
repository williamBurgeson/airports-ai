using System.Linq.Expressions;
using AirportsAi.Application.Sorting;

namespace AirportsAi.Infrastructure.Persistence.ReadRepositories;

internal static class QueryableSorting
{
    /// <summary>
    /// Sorts by the key, as the first sort when nothing is sorted yet, otherwise as the next one.
    /// </summary>
    public static IOrderedQueryable<T> SortBy<T, TKey>(
        this IQueryable<T> source,
        IOrderedQueryable<T>? sorted,
        Expression<Func<T, TKey>> key,
        SortDirection direction) =>
        (sorted, direction) switch
        {
            (null, SortDirection.Descending) => source.OrderByDescending(key),
            (null, _) => source.OrderBy(key),
            (_, SortDirection.Descending) => sorted.ThenByDescending(key),
            _ => sorted.ThenBy(key),
        };

    public static IQueryable<T> Page<T>(this IQueryable<T> source, Application.Paging.PageRequest page) =>
        source.Skip(page.Skip).Take(page.PageSize);
}
