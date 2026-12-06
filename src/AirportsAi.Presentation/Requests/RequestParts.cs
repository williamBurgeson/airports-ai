using AirportsAi.Application.Errors;
using AirportsAi.Application.Paging;
using AirportsAi.Domain.Geography;
using FluentResults;

namespace AirportsAi.Presentation.Requests;

/// <summary>
/// Turns the query string parameters shared by several requests into the values the queries take.
/// </summary>
public static class RequestParts
{
    public static PageRequest? Page(int? pageIndex, int? pageSize) =>
        pageIndex is null && pageSize is null
            ? null
            : new PageRequest(pageIndex ?? 0, pageSize ?? PageRequest.DefaultPageSize);

    /// <summary>
    /// No box when none of the four edges is given; an error when only some are.
    /// </summary>
    public static Result<GeoBox?> Box(double? minLat, double? maxLat, double? minLon, double? maxLon)
    {
        double?[] edges = [minLat, maxLat, minLon, maxLon];

        if (edges.All(e => e is null))
        {
            return Result.Ok<GeoBox?>(null);
        }

        if (edges.Any(e => e is null))
        {
            return Result.Fail<GeoBox?>(new ValidationError(
                [new ValidationFailure("box", "minLat, maxLat, minLon and maxLon must be given together.")]));
        }

        return Result.Ok<GeoBox?>(new GeoBox(minLat!.Value, maxLat!.Value, minLon!.Value, maxLon!.Value));
    }

    public static IReadOnlyList<string>? List(string[]? values) => values is { Length: > 0 } ? values : null;
}
