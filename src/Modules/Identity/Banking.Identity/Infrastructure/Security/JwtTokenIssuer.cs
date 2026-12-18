using System.Text;
using Banking.Identity.Core.Ports.Out;
using Banking.Identity.Domain;
using Banking.Shared.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Banking.Identity.Infrastructure.Security;

/// <summary>Issues an HS256-signed JWT. Anyone validating the token needs the same key, not this class.</summary>
internal sealed class JwtTokenIssuer(IOptions<JwtSettings> options, TimeProvider timeProvider) : ITokenIssuer
{
    private readonly JsonWebTokenHandler handler = new();

    public IssuedToken Issue(AppUser user)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.Add(settings.Ttl);

        var claims = new Dictionary<string, object>
        {
            ["sub"] = user.Username,
            ["role"] = RoleClaim(user.Role),
        };
        if (user.CustomerId is { } customerId)
        {
            claims["customer_id"] = customerId;
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret));
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            Claims = claims,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        });

        return new IssuedToken(token, expiresAt);
    }

    private static string RoleClaim(Role role) => role switch
    {
        Role.Teller => "TELLER",
        Role.Customer => "CUSTOMER",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
    };
}
