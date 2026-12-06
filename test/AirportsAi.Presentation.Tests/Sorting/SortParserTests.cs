using AirportsAi.Application.Errors;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AirportsAi.Presentation.Sorting;
using AwesomeAssertions;

namespace AirportsAi.Presentation.Tests.Sorting;

public class SortParserTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void No_Sort_Gives_No_Keys(string? sort) =>
        SortParser.Parse<AirportSortField>(sort).Value.Should().BeNull();

    [Fact]
    public void A_Field_Sorts_Ascending() =>
        SortParser.Parse<AirportSortField>("name").Value.Should().Equal(
            new SortKey<AirportSortField>(AirportSortField.Name, SortDirection.Ascending));

    [Fact]
    public void A_Minus_Sign_Sorts_Descending() =>
        SortParser.Parse<AirportSortField>("-latitude").Value.Should().Equal(
            new SortKey<AirportSortField>(AirportSortField.Latitude, SortDirection.Descending));

    [Fact]
    public void Several_Fields_Sort_In_Turn_Ignoring_Case_And_Spaces() =>
        SortParser.Parse<AirportSortField>(" TerritoryName , -NAME ").Value.Should().Equal(
            new SortKey<AirportSortField>(AirportSortField.TerritoryName, SortDirection.Ascending),
            new SortKey<AirportSortField>(AirportSortField.Name, SortDirection.Descending));

    [Theory]
    [InlineData("altitude")]
    [InlineData("1")]
    [InlineData("-")]
    [InlineData("name,altitude")]
    public void An_Unknown_Field_Is_A_Validation_Error_On_The_Sort_Parameter(string sort)
    {
        var result = SortParser.Parse<AirportSortField>(sort);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle().Which.Should().BeOfType<ValidationError>()
            .Which.Failures.Should().ContainSingle(f => f.PropertyName == SortParser.ParameterName);
    }

    [Fact]
    public void The_Error_Lists_The_Fields_That_Can_Be_Sorted_On() =>
        SortParser.Parse<ContinentSortField>("size").Errors.OfType<ValidationError>().Single()
            .Failures.Single().Message.Should().EndWith("Fields: code, name.");
}
