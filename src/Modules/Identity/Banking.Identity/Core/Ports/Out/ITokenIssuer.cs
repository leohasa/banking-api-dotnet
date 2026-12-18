using Banking.Identity.Domain;

namespace Banking.Identity.Core.Ports.Out;

internal sealed record IssuedToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>The core asks for a token for a user; the signed JWT format lives in the adapter.</summary>
internal interface ITokenIssuer
{
    IssuedToken Issue(AppUser user);
}
