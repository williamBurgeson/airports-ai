using AirportsAi.Contracts.Auth;

namespace AirportsAi.Client.Session;

/// <summary>
/// Signs in to the API's demo token endpoint, which stands in for a real identity provider, and
/// keeps the token until shortly before it expires, in the token store so that it outlives the
/// app. Alice unless told otherwise.
/// </summary>
public sealed class DemoUserSession(IAirportsApi api, ITokenStore store, TimeProvider timeProvider) : IUserSession
{
    public const string DefaultUser = "alice";

    // Renewed a little early, so a token is never sent just as it runs out.
    private static readonly TimeSpan RenewBeforeExpiry = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _signingIn = new(1, 1);
    private DemoTokenResponse? _token;
    private bool _loaded;

    public string User { get; set; } = DefaultUser;

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        await _signingIn.WaitAsync(cancellationToken);
        try
        {
            if (!_loaded)
            {
                _token = await store.LoadAsync(cancellationToken);
                _loaded = true;
            }

            if (!IsGood(_token))
            {
                _token = await api.SignInAsync(User, cancellationToken);
                await store.SaveAsync(_token, cancellationToken);
            }

            return _token!.AccessToken;
        }
        finally
        {
            _signingIn.Release();
        }
    }

    public async Task ForgetTokenAsync(CancellationToken cancellationToken = default)
    {
        await _signingIn.WaitAsync(cancellationToken);
        try
        {
            _token = null;
            _loaded = true;
            await store.ClearAsync(cancellationToken);
        }
        finally
        {
            _signingIn.Release();
        }
    }

    private bool IsGood(DemoTokenResponse? token) =>
        token is not null && token.User == User && token.ExpiresAt - RenewBeforeExpiry > timeProvider.GetUtcNow();
}
