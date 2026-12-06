using AirportsAi.Presentation.Responses;
using AwesomeAssertions;

namespace AirportsAi.Presentation.Tests.Responses;

public class ParameterNamesTests
{
    [Theory]
    [InlineData("Criteria.TerritoryCodes[1]", "territory[1]")]
    [InlineData("Criteria.AirportCodes[0]", "code[0]")]
    [InlineData("Criteria.Box.MaxLatitude", "maxLat")]
    [InlineData("Box.MinLongitude", "minLon")]
    [InlineData("Centre.Latitude", "lat")]
    [InlineData("Page.PageSize", "pageSize")]
    [InlineData("Criteria.ParentTerritoryCode", "parent")]
    [InlineData("Unit", "unit")]
    [InlineData("Code", "code")]
    public void Renames_A_Property_Path_To_Its_Query_Parameter(string path, string parameter) =>
        ParameterNames.ForPath(path).Should().Be(parameter);

    [Theory]
    [InlineData("CodeRules")]
    [InlineData("box")]
    [InlineData("Something.Else")]
    public void Leaves_Other_Names_Alone(string path) =>
        ParameterNames.ForPath(path).Should().Be(path);
}
