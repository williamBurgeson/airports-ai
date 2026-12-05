using System.Text.Json;
using AirportsAi.Application.Errors;
using AirportsAi.Application.Sorting;
using FluentResults;

namespace AirportsAi.Presentation.Sorting;

/// <summary>
/// Reads a sort parameter such as <c>territoryName,-name</c>: fields in order, separated by
/// commas, each descending when it starts with a minus sign.
/// </summary>
public static class SortParser
{
    public const string ParameterName = "sort";

    public static Result<IReadOnlyList<SortKey<TField>>?> Parse<TField>(string? sort)
        where TField : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return Result.Ok<IReadOnlyList<SortKey<TField>>?>(null);
        }

        var keys = new List<SortKey<TField>>();

        foreach (var part in sort.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var descending = part.StartsWith('-');
            var name = descending ? part[1..].Trim() : part;

            // Enum.TryParse also accepts numbers, which are not field names.
            if (name.Length == 0 || !char.IsLetter(name[0]) ||
                !Enum.TryParse<TField>(name, ignoreCase: true, out var field) || !Enum.IsDefined(field))
            {
                return Result.Fail<IReadOnlyList<SortKey<TField>>?>(new ValidationError(
                [
                    new ValidationFailure(
                        ParameterName,
                        $"'{part}' is not a field that can be sorted on. Fields: {string.Join(", ", FieldNames<TField>())}."),
                ]));
            }

            keys.Add(new SortKey<TField>(field, descending ? SortDirection.Descending : SortDirection.Ascending));
        }

        return Result.Ok<IReadOnlyList<SortKey<TField>>?>(keys);
    }

    private static IEnumerable<string> FieldNames<TField>()
        where TField : struct, Enum =>
        Enum.GetNames<TField>().Select(JsonNamingPolicy.CamelCase.ConvertName);
}
