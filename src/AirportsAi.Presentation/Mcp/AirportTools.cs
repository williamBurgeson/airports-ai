using System.ComponentModel;
using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// The airport tools offered to AI assistants. Each one calls the REST API with the caller's
/// token, so an assistant can never see or do more than its user could.
/// </summary>
[McpServerToolType]
public sealed class AirportTools(AirportsApiClient api)
{
    private const string TerritoryCodesHelp =
        "Two-letter territory codes, for example FI or UK. Note the United Kingdom is UK, not GB. " +
        "Use find_territories to look codes up by name.";

    private const string ContinentCodesHelp = "Continent codes: AF, AS, EU, NA, OC, SA. There is no Antarctica.";

    [McpServerTool(Name = "find_territories", ReadOnly = true, Title = "Find countries and territories")]
    [Description("Look up countries and territories, and their codes, by part of their name, by continent, or by the " +
                 "territory they belong to. Use this first to turn a country name into the code the other tools take.")]
    public Task<PagedResult<TerritoryDto>> FindTerritories(
        [Description("Part of the name, for example 'finland', 'kingdom' or 'ivory'. Case and accents are ignored.")] string? name = null,
        [Description(ContinentCodesHelp)] string[]? continents = null,
        [Description("Code of the territory these belong to, for example UK for its overseas territories.")] string? parent = null,
        [Description("How many to return, 1 to 250. Default 50.")] int maxResults = 50,
        CancellationToken cancellationToken = default) =>
        api.GetAsync<PagedResult<TerritoryDto>>(
            new ApiQuery("api/territories")
                .Add("name", name)
                .Add("continent", continents)
                .Add("parent", parent)
                .Add("pageSize", maxResults),
            cancellationToken);

    [McpServerTool(Name = "search_airports", ReadOnly = true, Title = "Search airports")]
    [Description("Search airports by territory, continent, part of the name or city, or a latitude/longitude box. " +
                 "Filters left out do not filter; values of one filter are alternatives; different filters must all match. " +
                 "Results come a page at a time; totalCount says how many match in all.")]
    public Task<PagedResult<AirportDto>> SearchAirports(
        [Description(TerritoryCodesHelp)] string[]? territories = null,
        [Description(ContinentCodesHelp)] string[]? continents = null,
        [Description("Part of the airport's name or city, for example 'heathrow' or 'paris'.")] string? name = null,
        [Description("Southern edge of a box, in decimal degrees. Give all four edges or none.")] double? minLatitude = null,
        [Description("Northern edge of a box.")] double? maxLatitude = null,
        [Description("Western edge of a box. A western edge greater than the eastern one crosses the 180° meridian.")] double? minLongitude = null,
        [Description("Eastern edge of a box.")] double? maxLongitude = null,
        [Description("Fields to sort by, for example 'territoryName,-name'; a minus sorts descending. Fields: code, name, " +
                     "city, territoryCode, territoryName, latitude, longitude.")] string? sort = null,
        [Description("Page to return, counting from 0.")] int pageIndex = 0,
        [Description("Airports per page, 1 to 100. Default 20.")] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        api.GetAsync<PagedResult<AirportDto>>(
            new ApiQuery("api/airports")
                .Add("territory", territories)
                .Add("continent", continents)
                .Add("name", name)
                .Add("minLat", minLatitude)
                .Add("maxLat", maxLatitude)
                .Add("minLon", minLongitude)
                .Add("maxLon", maxLongitude)
                .Add("sort", sort)
                .Add("pageIndex", pageIndex)
                .Add("pageSize", Math.Clamp(pageSize, 1, 100)),
            cancellationToken);

    [McpServerTool(Name = "airports_near", ReadOnly = true, Title = "Airports near a point")]
    [Description("Airports nearest a point first, each with its distance. With a radius, only airports within it; " +
                 "without one, the nearest airports of all. The assistant must supply the point: for 'near me', use the " +
                 "user's location if it was given.")]
    public Task<PagedResult<AirportWithDistanceDto>> AirportsNear(
        [Description("Latitude of the point, -90 to 90.")] double latitude,
        [Description("Longitude of the point, -180 to 180.")] double longitude,
        [Description("Only airports within this distance. Leave out for the nearest airports of all.")] double? radius = null,
        [Description("Unit of the radius and of the distances returned: kilometres, miles or nauticalMiles.")] string unit = "kilometres",
        [Description(TerritoryCodesHelp)] string[]? territories = null,
        [Description(ContinentCodesHelp)] string[]? continents = null,
        [Description("How many to return, 1 to 100. Default 10.")] int maxResults = 10,
        CancellationToken cancellationToken = default) =>
        api.GetAsync<PagedResult<AirportWithDistanceDto>>(
            new ApiQuery("api/airports/near")
                .Add("lat", latitude)
                .Add("lon", longitude)
                .Add("radius", radius)
                .Add("unit", unit)
                .Add("territory", territories)
                .Add("continent", continents)
                .Add("pageSize", Math.Clamp(maxResults, 1, 100)),
            cancellationToken);

    [McpServerTool(Name = "extreme_airports", ReadOnly = true, Title = "Most northerly, southerly, easterly or westerly airports")]
    [Description("The airports furthest in one direction, optionally within territories or continents. East and west go " +
                 "by longitude, so the most easterly and westerly are those nearest the 180° meridian.")]
    public Task<PagedResult<AirportDto>> ExtremeAirports(
        [Description("north, south, east or west.")] string direction,
        [Description(TerritoryCodesHelp)] string[]? territories = null,
        [Description(ContinentCodesHelp)] string[]? continents = null,
        [Description("How many to return, 1 to 50. Default 5.")] int count = 5,
        CancellationToken cancellationToken = default)
    {
        var sort = direction.Trim().ToLowerInvariant() switch
        {
            "north" => "-latitude",
            "south" => "latitude",
            "east" => "-longitude",
            "west" => "longitude",
            _ => throw new McpException($"'{direction}' is not a direction. Use north, south, east or west."),
        };

        return api.GetAsync<PagedResult<AirportDto>>(
            new ApiQuery("api/airports")
                .Add("territory", territories)
                .Add("continent", continents)
                .Add("sort", sort)
                .Add("pageSize", Math.Clamp(count, 1, 50)),
            cancellationToken);
    }

    [McpServerTool(Name = "get_airport", ReadOnly = true, Title = "Get an airport by code")]
    [Description("Details of the airport with a three-letter code, such as LHR. Usually one airport, but the data has a " +
                 "few codes shared by two. An empty list means no airport has the code.")]
    public async Task<IReadOnlyList<AirportDto>> GetAirport(
        [Description("The three-letter airport code, for example LHR.")] string code,
        CancellationToken cancellationToken = default) =>
        await api.GetOrDefaultAsync<IReadOnlyList<AirportDto>>(
            new ApiQuery($"api/airports/{Uri.EscapeDataString(code.Trim())}"), cancellationToken) ?? [];

    [McpServerTool(Name = "list_continents", ReadOnly = true, Title = "List continents")]
    [Description("The continents and their codes, which the other tools take, with each one's bounding box.")]
    public Task<PagedResult<ContinentDto>> ListContinents(CancellationToken cancellationToken = default) =>
        api.GetAsync<PagedResult<ContinentDto>>(new ApiQuery("api/continents"), cancellationToken);
}
