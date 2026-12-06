using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AirportsAi.Presentation.Auth;

/// <summary>
/// Token exchange done by the demo issuer, in the same app. With a real identity provider this
/// would be a call to its token endpoint with the token-exchange grant, and the service would
/// prove who it is with its own client credentials.
/// </summary>
public sealed class DemoTokenExchange(DemoTokenIssuer issuer, IOptions<DemoAuthOptions> options) : ITokenExchange
{
    public async Task<string> ExchangeAsync(
        string subjectToken,
        string subjectAudience,
        string targetAudience,
        string actor,
        CancellationToken cancellationToken)
    {
        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(
            subjectToken,
            DemoTokenIssuer.ValidationParameters(options.Value, subjectAudience));

        if (!validation.IsValid)
        {
            throw new TokenExchangeException(
                $"The token offered for exchange is not a valid token for {subjectAudience}.", validation.Exception);
        }

        return issuer.IssueOnBehalfOf((JsonWebToken)validation.SecurityToken, targetAudience, actor);
    }
}
