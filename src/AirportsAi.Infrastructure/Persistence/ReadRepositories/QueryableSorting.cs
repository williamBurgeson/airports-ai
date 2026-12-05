using System.Linq.Expressions;
using AirportsAi.Application.Paging;
using AirportsAi.Application.Sorting;

namespace AirportsAi.Infrastructure.Persistence.ReadRepositories;

internal static class QueryableSorting
{
    /// <summary>
    /// Applies the sort keys in turn, each through <paramref name="sortByKey"/>. Returns null when
    /// there are no keys, so the caller can add its default sort.
    /// </summary>
    public static IOrderedQueryable<T>? SortByKeys<T, TField>(
        this IQueryable<T> source,
        IReadOnlyList<SortKey<TField>>? sort,
        Func<IQueryable<T>, IOrderedQueryable<T>?, SortKey<TField>, IOrderedQueryable<T>> sortByKey)
        where TField : struct, Enum
    {
        IOrderedQueryable<T>? sorted = null;

        foreach (var key in sort ?? [])
        {
            sorted = sortByKey(source, sorted, key);
        }

        return sorted;
    }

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

    public static IQueryable<T> Page<T>(this IQueryable<T> source, PageRequest page) =>
        source.Skip(page.Skip).Take(page.PageSize);
}
