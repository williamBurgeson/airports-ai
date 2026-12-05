namespace AirportsAi.Application.Sorting;

/// <summary>
/// One field to sort by. Several keys sort by the first, then the next, and so on.
/// </summary>
public sealed record SortKey<TField>(TField Field, SortDirection Direction = SortDirection.Ascending)
    where TField : struct, Enum;
