using System.Text.Json;
using AirportsAi.Contracts.Ask;

namespace AirportsAi.Client.Chat;

/// <summary>
/// Reads the airports out of an answer's tool calls, whichever tools found them: a page of
/// airports, a page of airports with distances, or a list of airports. Results that are not
/// airports, such as territories, and failed calls are left out. An airport found twice appears
/// once, with its distance if any call measured one.
/// </summary>
public static class AirportCards
{
    public static IReadOnlyList<AirportCard> From(IEnumerable<AskToolCall> toolCalls)
    {
        Dictionary<string, AirportCard> cards = [];
        foreach (var call in toolCalls.Where(call => !call.IsError))
        {
            foreach (var card in Airports(call.Result))
            {
                if (!cards.TryGetValue(card.Code, out var known) || (known.Distance is null && card.Distance is not null))
                {
                    cards[card.Code] = card;
                }
            }
        }

        return [.. cards.Values];
    }

    // A page has its airports in "items"; a plain list is an array.
    private static IEnumerable<AirportCard> Airports(JsonElement result)
    {
        var items = result.ValueKind switch
        {
            JsonValueKind.Array => result,
            JsonValueKind.Object when result.TryGetProperty("items", out var page) && page.ValueKind == JsonValueKind.Array => page,
            _ => default,
        };

        return items.ValueKind == JsonValueKind.Array
            ? items.EnumerateArray().Select(Card).OfType<AirportCard>()
            : [];
    }

    private static AirportCard? Card(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (item.TryGetProperty("airport", out var airport))
        {
            return Airport(airport) is { } measured
                ? measured with { Distance = Number(item, "distance"), DistanceUnit = Text(item, "unit") }
                : null;
        }

        return Airport(item);
    }

    // Airports have coordinates; territories and continents, which also have codes and names, do not.
    private static AirportCard? Airport(JsonElement airport) =>
        Text(airport, "code") is { } code && Text(airport, "name") is { } name && airport.TryGetProperty("latitude", out _)
            ? new AirportCard(code, name, Text(airport, "city"), Text(airport, "territoryName"))
            : null;

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double? Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;
}
