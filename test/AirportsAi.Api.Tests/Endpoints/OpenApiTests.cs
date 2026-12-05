using AwesomeAssertions;

namespace AirportsAi.Api.Tests.Endpoints;

public class OpenApiTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task The_Document_Describes_Every_Route()
    {
        var document = await (await api.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        string[] routes =
        [
            "/api/airports", "/api/airports/near", "/api/airports/{code}",
            "/api/territories", "/api/territories/{code}",
            "/api/continents", "/api/continents/intersecting", "/api/continents/{code}",
        ];
        foreach (var route in routes)
        {
            document.Should().Contain($"\"{route}\"");
        }
    }

    [Fact]
    public async Task The_Document_Names_Enum_Values_As_The_Api_Takes_Them() =>
        (await (await api.GetAsync("/openapi/v1.json")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("\"nauticalMiles\"");

    [Fact]
    public async Task The_Browsable_Reference_Is_Served() =>
        (await api.GetAsync("/scalar")).IsSuccessStatusCode.Should().BeTrue();
}
