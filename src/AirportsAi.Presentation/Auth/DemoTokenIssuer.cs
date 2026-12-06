using System.Security.Claims;
using System.Text;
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
    public (string Token, DateTimeOffset ExpiresAt) Issue(DemoUser user)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(settings.TokenLifetimeMinutes);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Name, user.Name),
            new(AuthClaims.Role, user.Role),
        ];

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey(settings), SecurityAlgorithms.HmacSha256),
        });

        return (token, expiresAt);
    }

    public static SymmetricSecurityKey SigningKey(DemoAuthOptions settings) =>
        new(Encoding.UTF8.GetBytes(settings.SigningKey));
}
