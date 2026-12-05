using AirportsAi.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AirportsAi.Infrastructure.Tests.Persistence;

/// <summary>
/// A reference data database built and seeded through the same registration and startup path
/// as the app, under its own name so no other test class shares it.
/// </summary>
public sealed class ReferenceDataFixture : IDisposable
{
    private readonly ServiceProvider _services;

    public ReferenceDataFixture()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{DependencyInjection.ReferenceDataConnectionStringName}"] =
                    $"Data Source=ReferenceDataTests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared",
            })
            .Build();

        _services = new ServiceCollection()
            .AddInfrastructure(configuration)
            .BuildServiceProvider();

        _services.InitialiseReferenceData();
    }

    public void InitialiseAgain() => _services.InitialiseReferenceData();

    public T Query<T>(Func<ReferenceDataContext, T> query)
    {
        using var scope = _services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<ReferenceDataContext>());
    }

    public async Task<TResult> UseAsync<TService, TResult>(Func<TService, Task<TResult>> use)
        where TService : notnull
    {
        using var scope = _services.CreateScope();
        return await use(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public void Dispose() => _services.Dispose();
}
