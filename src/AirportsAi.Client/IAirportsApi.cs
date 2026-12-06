using AirportsAi.Contracts.Ask;
using AirportsAi.Contracts.Auth;

namespace AirportsAi.Client;

/// <summary>
/// The Airports AI API as the app's view models use it. <see cref="AirportsApiClient"/> is the real
/// one; tests use a fake.
/// </summary>
public interface IAirportsApi
{
    /// <summary>
    /// Signs in as a demo user, for example "alice" or "bob", and returns a token for the API.
    /// </summary>
    Task<DemoTokenResponse> SignInAsync(string user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks a question and yields each step of the answer as it happens, ending with
    /// <see cref="AskEvent.Answered"/> or <see cref="AskEvent.Failed"/>.
    /// </summary>
    IAsyncEnumerable<AskEvent> AskAsync(AskRequest question, string accessToken, CancellationToken cancellationToken = default);
}
