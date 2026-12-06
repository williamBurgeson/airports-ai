using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace AirportsAi.Api.Tests.Endpoints;

/// <summary>
/// The MCP server as an AI host sees it: a real MCP client connecting over HTTP with a user's token
/// for the MCP server, listing and calling the tools, which call the REST API with a token made by
/// exchange. The REST API refuses MCP tokens, so every successful tool call here proves the exchange.
/// </summary>
public class McpServerTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task The_Server_Refuses_A_Client_Without_A_Token()
    {
        using var content = new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""", Encoding.UTF8, "application/json");
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/event-stream");

        using var response = await client.PostAsync("/mcp", content, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_Server_Refuses_A_Token_For_The_Rest_Api()
    {
        using var content = new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""", Encoding.UTF8, "application/json");
        var client = await api.ClientForAsync(AirportsAiApiFactory.Alice, AirportsAiApiFactory.ApiAudience);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/event-stream");

        using var response = await client.PostAsync("/mcp", content, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized, "a token for the REST API is not a token for the MCP server");
    }

    [Fact]
    public async Task The_Server_Offers_The_Six_Airport_Tools_All_Read_Only()
    {
        await using var mcp = await ConnectAsync();

        var tools = await mcp.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        tools.Select(t => t.Name).Should().BeEquivalentTo(
            ["find_territories", "search_airports", "airports_near", "extreme_airports", "get_airport", "list_continents"]);
        tools.Should().OnlyContain(t => !string.IsNullOrWhiteSpace(t.Description));
        tools.Should().OnlyContain(t => t.ProtocolTool.Annotations!.ReadOnlyHint == true);
    }

    [Fact]
    public async Task Find_Territories_Turns_A_Name_Into_A_Code() =>
        Codes(await CallAsync("find_territories", new() { ["name"] = "finland" })).Should().Equal("FI");

    [Fact]
    public async Task Search_Airports_Filters_By_Territory() =>
        (await CallAsync("search_airports", new() { ["territories"] = new[] { "FI" } }))
            .GetProperty("totalCount").GetInt32().Should().Be(27);

    [Fact]
    public async Task Airports_Near_Returns_The_Nearest_First_With_Distances()
    {
        var page = await CallAsync("airports_near", new()
        {
            ["point"] = Json(new { latitude = 51.5074, longitude = -0.1278 }),
            ["radius"] = 50,
            ["unit"] = "miles",
        });

        var nearest = page.GetProperty("items")[0];
        nearest.GetProperty("airport").GetProperty("code").GetString().Should().Be("LCY");
        nearest.GetProperty("distance").GetDouble().Should().BeApproximately(7.82, 0.01);
        page.GetProperty("totalCount").GetInt32().Should().Be(15);
    }

    [Fact]
    public async Task Tool_Results_Name_Enum_Values_As_The_Rest_Api_Does()
    {
        var page = await CallAsync("airports_near", new()
        {
            ["point"] = Json(new { latitude = 51.5074, longitude = -0.1278 }),
            ["unit"] = "nauticalMiles",
            ["maxResults"] = 1,
        });

        page.GetProperty("items")[0].GetProperty("unit").GetString().Should().Be("nauticalMiles");
    }

    [Fact]
    public async Task Search_Airports_Takes_A_Box_Which_May_Cross_The_180th_Meridian() =>
        (await CallAsync("search_airports", new()
        {
            ["box"] = Json(new { minLatitude = -60, maxLatitude = 60, minLongitude = 170, maxLongitude = -170 }),
        }))
        .GetProperty("totalCount").GetInt32().Should().Be(44);

    [Fact]
    public async Task Related_Coordinates_Arrive_As_One_Argument_The_Model_Fills_In_Whole()
    {
        await using var mcp = await ConnectAsync();
        var tools = await mcp.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        var near = tools.Single(t => t.Name == "airports_near").JsonSchema;
        near.GetProperty("required").EnumerateArray().Select(r => r.GetString()).Should().Contain("point");
        near.GetProperty("properties").GetProperty("point").GetProperty("properties").EnumerateObject()
            .Select(p => p.Name).Should().BeEquivalentTo(["latitude", "longitude"]);

        var search = tools.Single(t => t.Name == "search_airports").JsonSchema;
        search.GetProperty("properties").TryGetProperty("box", out _).Should().BeTrue();
        search.GetProperty("properties").TryGetProperty("minLatitude", out _).Should().BeFalse("the box's edges travel together");
    }

    [Theory]
    [InlineData("north", null, "YLT")]
    [InlineData("north", "EU", "LYR")]
    [InlineData("south", null, "USH")]
    public async Task Extreme_Airports_Finds_The_Furthest_In_A_Direction(string direction, string? continent, string expectedCode)
    {
        var arguments = new Dictionary<string, object?> { ["direction"] = direction, ["count"] = 1 };
        if (continent is not null)
        {
            arguments["continents"] = new[] { continent };
        }

        Codes(await CallAsync("extreme_airports", arguments)).Should().Equal(expectedCode);
    }

    [Fact]
    public async Task Get_Airport_Returns_Every_Airport_With_The_Code() =>
        (await CallAsync("get_airport", new() { ["code"] = "mnl" })).GetArrayLength().Should().Be(2);

    [Fact]
    public async Task Get_Airport_Returns_An_Empty_List_For_An_Unknown_Code() =>
        (await CallAsync("get_airport", new() { ["code"] = "zzz" })).GetArrayLength().Should().Be(0);

    [Fact]
    public async Task List_Continents_Returns_All_Six() =>
        Codes(await CallAsync("list_continents", [])).Should().Equal("AF", "AS", "EU", "NA", "OC", "SA");

    [Fact]
    public async Task A_Request_The_Api_Rejects_Comes_Back_As_A_Tool_Error_The_Assistant_Can_Read()
    {
        await using var mcp = await ConnectAsync();

        var result = await mcp.CallToolAsync(
            "search_airports",
            new Dictionary<string, object?> { ["territories"] = new[] { "FIN" } },
            cancellationToken: TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        Text(result).Should().Contain("territory[0]").And.Contain("must be 2 letters");
    }

    [Fact]
    public async Task An_Unknown_Direction_Comes_Back_As_A_Tool_Error()
    {
        await using var mcp = await ConnectAsync();

        var result = await mcp.CallToolAsync(
            "extreme_airports",
            new Dictionary<string, object?> { ["direction"] = "up" },
            cancellationToken: TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        Text(result).Should().Contain("'up' is not a direction");
    }

    [Fact]
    public async Task The_Tools_Act_As_The_Caller_So_A_Viewer_Can_Use_Them_Too()
    {
        await using var mcp = await ConnectAsync(AirportsAiApiFactory.Bob);

        var result = await mcp.CallToolAsync("list_continents", cancellationToken: TestContext.Current.CancellationToken);

        result.IsError.Should().NotBe(true);
    }

    private async Task<McpClient> ConnectAsync(string user = AirportsAiApiFactory.Alice)
    {
        var httpClient = await api.ClientForAsync(user, AirportsAiApiFactory.McpAudience);
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(httpClient.BaseAddress!, "mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
            },
            httpClient,
            ownsHttpClient: true);

        return await McpClient.CreateAsync(transport, cancellationToken: TestContext.Current.CancellationToken);
    }

    // Calls the tool as Alice and returns its result's JSON.
    private async Task<JsonElement> CallAsync(string tool, Dictionary<string, object?> arguments)
    {
        await using var mcp = await ConnectAsync();
        var result = await mcp.CallToolAsync(tool, arguments, cancellationToken: TestContext.Current.CancellationToken);

        result.IsError.Should().NotBe(true, Text(result));
        return JsonDocument.Parse(Text(result)).RootElement.Clone();
    }

    private static JsonElement Json(object value) => JsonSerializer.SerializeToElement(value);

    private static IEnumerable<string?> Codes(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("code").GetString());

    private static string Text(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
