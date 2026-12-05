using AirportsAi.Application.Errors;
using AirportsAi.Application.Queries;
using AirportsAi.Application.ReadRepositories;
using AwesomeAssertions;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace AirportsAi.Application.Tests.Queries;

/// <summary>
/// Queries sent through MediatR as the app registers it, with substitute repositories.
/// </summary>
public sealed class QueryPipelineTests : IDisposable
{
    private readonly IAirportReadRepository _airports = Substitute.For<IAirportReadRepository>();
    private readonly ServiceProvider _services;

    public QueryPipelineTests()
    {
        _services = new ServiceCollection()
            .AddLogging()
            .AddApplication()
            .AddSingleton(_airports)
            .AddSingleton(Substitute.For<ITerritoryReadRepository>())
            .AddSingleton(Substitute.For<IContinentReadRepository>())
            .BuildServiceProvider();
    }

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task An_Invalid_Query_Fails_Validation_Without_Reaching_The_Repository()
    {
        var result = await Send(new GetAirportsByCodeQuery("L1"));

        result.Errors.Should().ContainSingle().Which.Should().BeOfType<ValidationError>()
            .Which.Failures.Should().ContainSingle(f => f.PropertyName == nameof(GetAirportsByCodeQuery.Code));
        await _airports.DidNotReceiveWithAnyArgs().GetByCodeAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_Valid_Query_Reaches_Its_Handler()
    {
        _airports.GetByCodeAsync("LHR", Arg.Any<CancellationToken>())
            .Returns([new AirportDto(1, "LHR", "Heathrow", "London", "UK", "United Kingdom", 51.477, -0.461)]);

        var result = await Send(new GetAirportsByCodeQuery("LHR"));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Every_Query_Has_A_Validator_Registered()
    {
        var queryTypes = typeof(DependencyInjection).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>)))
            .ToList();

        queryTypes.Should().HaveCountGreaterThanOrEqualTo(8, "there are eight queries so far");

        using var scope = _services.CreateScope();
        foreach (var queryType in queryTypes)
        {
            var validators = scope.ServiceProvider.GetServices(typeof(IValidator<>).MakeGenericType(queryType));
            validators.Should().NotBeEmpty($"{queryType.Name} should have a validator");
        }
    }

    private async Task<TResponse> Send<TResponse>(IRequest<TResponse> query)
    {
        using var scope = _services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(query, TestContext.Current.CancellationToken);
    }
}
