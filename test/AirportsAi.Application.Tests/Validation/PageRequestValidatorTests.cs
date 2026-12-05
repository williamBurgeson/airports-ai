using AirportsAi.Application.Paging;
using AirportsAi.Application.Validation;
using AwesomeAssertions;

namespace AirportsAi.Application.Tests.Validation;

public class PageRequestValidatorTests
{
    private readonly PageRequestValidator _validator = new();

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 50)]
    [InlineData(0, PageRequest.MaxPageSize)]
    public void Accepts_A_Page_Within_Limits(int pageIndex, int pageSize) =>
        _validator.Validate(new PageRequest(pageIndex, pageSize)).IsValid.Should().BeTrue();

    [Theory]
    [InlineData(-1, 50, nameof(PageRequest.PageIndex))]
    [InlineData(0, 0, nameof(PageRequest.PageSize))]
    [InlineData(0, PageRequest.MaxPageSize + 1, nameof(PageRequest.PageSize))]
    public void Rejects_A_Page_Outside_Limits(int pageIndex, int pageSize, string property) =>
        _validator.Validate(new PageRequest(pageIndex, pageSize)).Errors
            .Should().ContainSingle(e => e.PropertyName == property);
}
