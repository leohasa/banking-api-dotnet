namespace Banking.Shared.Infrastructure.Security;

/// <summary>Jwt:* settings. The secret comes from user-secrets or the Jwt__Secret variable, never from Git.</summary>
public sealed class JwtSettings
{
    public const string Section = "Jwt";

    public string Secret { get; set; } = "";
    public string Issuer { get; set; } = "banking-api";
    public TimeSpan Ttl { get; set; } = TimeSpan.FromMinutes(30);
}
