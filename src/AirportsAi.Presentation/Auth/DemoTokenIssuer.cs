using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AirportsAi.Presentation.Auth;

/// <summary>
/// Signs a token for a demo user without asking for a password. It stands in for an identity
/// provider so the rest of the app can be secured as it would be with a real one.
/// </summary>
public sealed class DemoTokenIssuer(IOptions<DemoAuthOptions> options, TimeProvider timeProvider)
{
    public (string Token, DateTimeOffset ExpiresAt) Issue(DemoUser user, string audience)
    {
        var expiresAt = timeProvider.GetUtcNow().AddMinutes(options.Value.TokenLifetimeMinutes);

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.Id,
            [JwtRegisteredClaimNames.Name] = user.Name,
            [AuthClaims.Role] = user.Role,
        };

        return (Sign(claims, audience, expiresAt), expiresAt);
    }

    /// <summary>
    /// A short-lived token for the target audience, for the same user as the subject token, with
    /// the actor recorded and any earlier actor nested inside it.
    /// </summary>
    public string IssueOnBehalfOf(JsonWebToken subject, string targetAudience, string actor)
    {
        var expiresAt = timeProvider.GetUtcNow().AddMinutes(options.Value.ExchangedTokenLifetimeMinutes);

        var actorClaim = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = actor };
        if (subject.TryGetPayloadValue<JsonElement>(AuthClaims.Actor, out var earlierActor))
        {
            actorClaim[AuthClaims.Actor] = earlierActor;
        }

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = subject.Subject,
            [JwtRegisteredClaimNames.Name] = subject.GetClaim(JwtRegisteredClaimNames.Name).Value,
            [AuthClaims.Role] = subject.GetClaim(AuthClaims.Role).Value,
            [AuthClaims.Actor] = actorClaim,
        };

        return Sign(claims, targetAudience, expiresAt);
    }

    /// <summary>
    /// The checks a service makes on a token for its own audience: signature, issuer, audience
    /// and expiry.
    /// </summary>
    public static TokenValidationParameters ValidationParameters(DemoAuthOptions settings, string audience) => new()
    {
        ValidIssuer = settings.Issuer,
        ValidAudience = audience,
        IssuerSigningKey = SigningKey(settings),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = JwtRegisteredClaimNames.Name,
        RoleClaimType = AuthClaims.Role,
    };

    public static SymmetricSecurityKey SigningKey(DemoAuthOptions settings) =>
        new(Encoding.UTF8.GetBytes(settings.SigningKey));

    private string Sign(Dictionary<string, object> claims, string audience, DateTimeOffset expiresAt)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow();

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey(settings), SecurityAlgorithms.HmacSha256),
        });
    }
}
