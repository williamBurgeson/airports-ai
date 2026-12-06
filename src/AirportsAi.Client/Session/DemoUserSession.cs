using AirportsAi.Contracts.Auth;

namespace AirportsAi.Client.Session;

/// <summary>
/// Signs in to the API's demo token endpoint, which stands in for a real identity provider, and
/// keeps the token until shortly before it expires. Alice unless told otherwise.
/// </summary>
public sealed class DemoUserSession(IAirportsApi api, TimeProvider timeProvider) : IUserSession
{
    public const string DefaultUser = "alice";

    // Renewed a little early, so a token is never sent just as it runs out.
    private static readonly TimeSpan RenewBeforeExpiry = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _signingIn = new(1, 1);
    private DemoTokenResponse? _token;

    public string User { get; set; } = DefaultUser;

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        await _signingIn.WaitAsync(cancellationToken);
        try
        {
            if (_token is null || _token.User != User || _token.ExpiresAt - RenewBeforeExpiry <= timeProvider.GetUtcNow())
            {
                _token = await api.SignInAsync(User, cancellationToken);
            }

            return _token.AccessToken;
        }
        finally
        {
            _signingIn.Release();
        }
    }

    public void ForgetToken() => _token = null;
}
