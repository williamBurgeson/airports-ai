using Microsoft.Extensions.Logging;

namespace AirportsAi.Infrastructure.Tests.Logging;

/// <summary>
/// Writes log messages to the output of the test that is running, so they appear against that
/// test in Test Explorer or a detailed dotnet test run. Messages logged outside a test are dropped.
/// </summary>
public sealed class TestOutputLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new TestOutputLogger();

    public void Dispose()
    {
    }

    private sealed class TestOutputLogger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            TestContext.Current.TestOutputHelper?.WriteLine(formatter(state, exception));
    }
}
