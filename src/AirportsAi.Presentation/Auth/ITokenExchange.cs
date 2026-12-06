namespace AirportsAi.Presentation.Auth;

/// <summary>
/// On-behalf-of token exchange (RFC 8693): a service that received a user's token swaps it for one
/// issued for the next service it calls, for the same user, with itself recorded as the actor.
/// A token is never passed on as it is.
/// </summary>
public interface ITokenExchange
{
    /// <param name="subjectToken">The token the service received.</param>
    /// <param name="subjectAudience">The audience that token must have: the service's own.</param>
    /// <param name="targetAudience">The audience of the service about to be called.</param>
    /// <param name="actor">The service doing the exchange, recorded in the new token.</param>
    Task<string> ExchangeAsync(
        string subjectToken,
        string subjectAudience,
        string targetAudience,
        string actor,
        CancellationToken cancellationToken);
}
