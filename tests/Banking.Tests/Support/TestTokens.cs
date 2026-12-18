using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Banking.Tests.Support;

/// <summary>
/// Real signed tokens (there is no login slice yet). FastEndpoints' JwtBearer.CreateToken is not used
/// here: it needs the service resolver of a running FastEndpoints app.
/// </summary>
internal static class TestTokens
{
    public static AuthenticationHeaderValue Teller() => Bearer(BankingApiFactory.JwtSecret, "cajero.prueba", "TELLER");

    public static AuthenticationHeaderValue Customer(long customerId) =>
        Bearer(BankingApiFactory.JwtSecret, "cliente.prueba", "CUSTOMER", new Claim("customer_id", customerId.ToString()));

    /// <summary>A teller token signed with a key the API does not trust.</summary>
    public static AuthenticationHeaderValue SignedWithAnotherKey() =>
        Bearer("another-secret-that-is-also-long-enough-32", "cajero.prueba", "TELLER");

    /// <summary>A teller token that expired 90 s ago: beyond the 60 s clock skew, within .NET's default 5 min.</summary>
    public static AuthenticationHeaderValue Expired() =>
        Bearer(BankingApiFactory.JwtSecret, "cajero.prueba", "TELLER", expiresAt: DateTime.UtcNow.AddSeconds(-90));

    /// <summary>A teller token signed with the right key but HS512, an algorithm the API does not accept.</summary>
    public static AuthenticationHeaderValue SignedWithHs512() =>
        Bearer(BankingApiFactory.JwtSecret, "cajero.prueba", "TELLER", algorithm: SecurityAlgorithms.HmacSha512);

    /// <summary>A teller token issued by someone else, signed with the right key.</summary>
    public static AuthenticationHeaderValue FromAnotherIssuer() =>
        Bearer(BankingApiFactory.JwtSecret, "cajero.prueba", "TELLER", issuer: "another-issuer");

    private static AuthenticationHeaderValue Bearer(string secret, string subject, string role, params Claim[] claims) =>
        Bearer(secret, subject, role, claims, "banking-api", DateTime.UtcNow.AddMinutes(5));

    private static AuthenticationHeaderValue Bearer(
        string secret, string subject, string role, Claim[]? claims = null, string issuer = "banking-api", DateTime? expiresAt = null,
        string algorithm = SecurityAlgorithms.HmacSha256)
    {
        var expires = expiresAt ?? DateTime.UtcNow.AddMinutes(5);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Subject = new ClaimsIdentity([new Claim("sub", subject), new Claim("role", role), .. claims ?? []]),
            IssuedAt = expires.AddMinutes(-30),
            NotBefore = expires.AddMinutes(-30),
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), algorithm),
        });
        return new AuthenticationHeaderValue("Bearer", token);
    }
}
