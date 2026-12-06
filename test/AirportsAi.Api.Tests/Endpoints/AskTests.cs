using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AirportsAi.Api.Tests.Fakes;
using AirportsAi.Application.Ai;
using AirportsAi.Presentation.Ask;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;

namespace AirportsAi.Api.Tests.Endpoints;

/// <summary>
/// POST /api/ask with a scripted model: the real tool-calling loop runs, the tools are called on
/// the real MCP server, and the MCP server calls the real REST API.
/// </summary>
public class AskTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task Answers_With_The_Models_Text_And_The_Data_From_Each_Tool()
    {
        UseScript(ScriptedChatClient.CallThenAnswer(
            "extreme_airports",
            new() { ["direction"] = "north", ["count"] = 1 },
            "The most northerly airport is Alert, in Canada."));

        var answer = await AskAsync(new AskRequest("What is the most northerly airport in the world?"));

        answer.Answer.Should().Be("The most northerly airport is Alert, in Canada.");
        var call = answer.ToolCalls.Should().ContainSingle().Subject;
        call.Tool.Should().Be("extreme_airports");
        call.IsError.Should().BeFalse();
        call.Result.GetProperty("items")[0].GetProperty("code").GetString().Should().Be("YLT");
    }

    [Fact]
    public async Task Offers_The_Model_The_MCP_Servers_Tools()
    {
        UseScript(_ => new ChatResponse(new ChatMessage(ChatRole.Assistant, "Hello.")));

        await AskAsync(new AskRequest("Hello?"));

        api.Model.Calls[0].Options!.Tools!.Select(t => t.Name).Should().BeEquivalentTo(
            ["find_territories", "search_airports", "airports_near", "extreme_airports", "get_airport", "list_continents"]);
    }

    [Fact]
    public async Task Tells_The_Model_The_Users_Location_When_Given()
    {
        UseScript(_ => new ChatResponse(new ChatMessage(ChatRole.Assistant, "Noted.")));

        await AskAsync(new AskRequest("Airports near me?", new AskLocation(51.5, -0.13)));

        SystemMessage().Should().Contain("latitude 51.5, longitude -0.13");
    }

    [Fact]
    public async Task Tells_The_Model_To_Take_Airport_Facts_From_The_Tools_But_Allows_Its_Knowledge_Of_Places()
    {
        UseScript(_ => new ChatResponse(new ChatMessage(ChatRole.Assistant, "Noted.")));

        await AskAsync(new AskRequest("Airports near Ankara?"));

        SystemMessage().Should().Contain("every fact about airports from the tools")
            .And.Contain("about where places are");
    }

    [Fact]
    public async Task Tells_The_Model_Not_To_Repeat_Searches()
    {
        UseScript(_ => new ChatResponse(new ChatMessage(ChatRole.Assistant, "Noted.")));

        await AskAsync(new AskRequest("Airports near Ankara?"));

        SystemMessage().Should().Contain("do not repeat a search");
    }

    [Fact]
    public async Task Tells_The_Model_To_Keep_Its_Formatting_Light()
    {
        UseScript(_ => new ChatResponse(new ChatMessage(ChatRole.Assistant, "Noted.")));

        await AskAsync(new AskRequest("Airports in Finland?"));

        SystemMessage().Should().Contain("light Markdown only")
            .And.Contain("No headings, tables or code blocks");
    }

    [Fact]
    public async Task Tells_The_Model_When_The_User_Has_Not_Shared_A_Location()
    {
        UseScript(_ => new ChatResponse(new ChatMessage(ChatRole.Assistant, "Noted.")));

        await AskAsync(new AskRequest("Airports near me?"));

        SystemMessage().Should().Contain("has not shared their location");
    }

    [Fact]
    public async Task Reports_A_Tool_Call_The_Api_Rejected_As_An_Error()
    {
        UseScript(ScriptedChatClient.CallThenAnswer(
            "search_airports",
            new() { ["territories"] = new[] { "FIN" } },
            "Sorry, that code was wrong."));

        var answer = await AskAsync(new AskRequest("Airports in Finland?"));

        var call = answer.ToolCalls.Should().ContainSingle().Subject;
        call.IsError.Should().BeTrue();
        call.Result.ToString().Should().Contain("territory[0]");
    }

    [Fact]
    public async Task The_Model_Never_Sees_The_Users_Token()
    {
        UseScript(ScriptedChatClient.CallThenAnswer("list_continents", [], "There are six."));

        await AskAsync(new AskRequest("Which continents are there?"));

        var everythingSent = string.Join("\n", api.Model.Calls.SelectMany(c => c.Messages).Select(m => m.ToString()));
        everythingSent.Should().NotContain("eyJ", "JWTs start with eyJ, and none should reach the model");
    }

    [Fact]
    public async Task Says_So_When_The_AI_Is_Unavailable()
    {
        UseScript(_ => throw new AiUnavailableException("Today's allowance of free AI calls has been used up."));

        using var response = await PostAsync(new AskRequest("Anything?"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(AirportsAiApiFactory.Json, TestContext.Current.CancellationToken);
        problem!.Detail.Should().StartWith("Today's allowance");
    }

    [Fact]
    public async Task Says_So_When_No_Answer_Comes_Within_The_Deadline()
    {
        UseScript(_ => new ChatResponse(new ChatMessage(ChatRole.Assistant, "Too late.")));
        api.Model.Delay = TimeSpan.FromMinutes(5);
        using var hurried = api.WithWebHostBuilder(builder => builder.UseSetting("Ask:DeadlineSeconds", "1"));
        using var client = hurried.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await api.TokenForAsync(AirportsAiApiFactory.Alice));

        using var response = await client.PostAsJsonAsync("/api/ask", new AskRequest("Anything?"), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(AirportsAiApiFactory.Json, TestContext.Current.CancellationToken);
        problem!.Detail.Should().StartWith("The AI took longer than the 1-second limit");
    }

    [Fact]
    public async Task Refuses_A_Request_Without_A_Token() =>
        (await PostAsync(new AskRequest("Anything?"), user: null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Rejects_An_Empty_Question() =>
        (await (await PostAsync(new AskRequest(""))).ShouldBeValidationProblemAsync()).Should().NotBeEmpty();

    [Fact]
    public async Task Rejects_A_Location_Off_The_Map() =>
        (await (await PostAsync(new AskRequest("Near me?", new AskLocation(95, 0)))).ShouldBeValidationProblemAsync())
            .Should().NotBeEmpty();

    private void UseScript(Func<IReadOnlyList<ChatMessage>, ChatResponse> script)
    {
        api.Model.Reset();
        api.Model.Script = script;
    }

    private string SystemMessage() =>
        api.Model.Calls[0].Messages.Single(m => m.Role == ChatRole.System).Text;

    private async Task<HttpResponseMessage> PostAsync(AskRequest request, string? user = AirportsAiApiFactory.Alice) =>
        await (await api.ClientForAsync(user)).PostAsJsonAsync("/api/ask", request, TestContext.Current.CancellationToken);

    private async Task<AskResponse> AskAsync(AskRequest request)
    {
        using var response = await PostAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return (await response.Content.ReadFromJsonAsync<AskResponse>(AirportsAiApiFactory.Json, TestContext.Current.CancellationToken))!;
    }
}
