using Microsoft.Data.Sqlite;

namespace AirportsAi.Infrastructure.Persistence;

/// <summary>
/// An in-memory SQLite database exists only while at least one connection to it is open. This
/// holds one open for the life of the app; each DbContext opens its own connection alongside it.
/// </summary>
public sealed class ReferenceDataKeepAliveConnection(string connectionString) : IDisposable
{
    private readonly SqliteConnection _connection = new(connectionString);

    public void Open() => _connection.Open();

    public void Dispose() => _connection.Dispose();
}
