using AirportsAi.Infrastructure.Persistence;
using AirportsAi.Infrastructure.Tests.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AirportsAi.Infrastructure.Tests.Persistence;

/// <summary>
/// A reference data database built and seeded through the same registration and startup path
/// as the app, under its own name so no other test class shares it. Set the environment variable
/// AIRPORTSAI_LOG_SQL to true to see the SQL each test runs in its output.
/// </summary>
public sealed class ReferenceDataFixture : IDisposable
{
    public const string LogSqlVariable = "AIRPORTSAI_LOG_SQL";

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

        var services = new ServiceCollection().AddInfrastructure(configuration);

        if (bool.TryParse(Environment.GetEnvironmentVariable(LogSqlVariable), out var logSql) && logSql)
        {
            services.AddLogging(logging => logging
                .AddProvider(new TestOutputLoggerProvider())
                .SetMinimumLevel(LogLevel.Warning)
                .AddFilter(DbLoggerCategory.Database.Command.Name, LogLevel.Information));
        }

        _services = services.BuildServiceProvider();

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
