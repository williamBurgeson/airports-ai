using AirportsAi.Contracts.Auth;

namespace AirportsAi.Client.Session;

/// <summary>
/// Where the app keeps its token between runs. The token is only a convenience: if it cannot be
/// kept or read back, the app signs in again.
/// </summary>
public interface ITokenStore
{
    Task<DemoTokenResponse?> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(DemoTokenResponse token, CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
}
