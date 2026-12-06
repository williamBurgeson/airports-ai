using AirportsAi.Contracts.Auth;

namespace AirportsAi.Client.Session;

/// <summary>
/// Keeps the token only while the app runs. The default, for a host with nowhere safer to keep it.
/// </summary>
public sealed class InMemoryTokenStore : ITokenStore
{
    private DemoTokenResponse? _token;

    public Task<DemoTokenResponse?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(_token);

    public Task SaveAsync(DemoTokenResponse token, CancellationToken cancellationToken = default)
    {
        _token = token;
        return Task.CompletedTask;
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _token = null;
        return Task.CompletedTask;
    }
}
