namespace AirportsAi.Client.Session;

/// <summary>
/// Who the app is signed in as, and a current token for the API on their behalf.
/// </summary>
public interface IUserSession
{
    /// <summary>
    /// The demo user to sign in as, for example "alice" or "bob".
    /// </summary>
    string User { get; }

    /// <summary>
    /// A token that is still good, signing in first if there is none or it is about to expire.
    /// </summary>
    Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Drops the token, kept or not, for when the API refused it, so the next call signs in afresh.
    /// </summary>
    Task ForgetTokenAsync(CancellationToken cancellationToken = default);
}
