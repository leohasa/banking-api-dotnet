using Banking.Identity.Core.Ports.Out;

namespace Banking.Identity.Infrastructure.Security;

/// <summary>BCrypt adaptive password verification (intentionally slow).</summary>
internal sealed class BCryptPasswordHasher : IPasswordHasher
{
    // Dummy hash of an unknown random value used when the user does not exist.
    private const string UnknownUserHash = "$2a$10$YICK6NJnpNAAyXJv298Y1e5rTzRYck0XqHOly6U2LSGCp6BSi0cSm";

    public bool Matches(string rawPassword, string? passwordHash)
    {
        if (passwordHash is null)
        {
            BCrypt.Net.BCrypt.Verify(rawPassword, UnknownUserHash);
            return false;
        }

        return BCrypt.Net.BCrypt.Verify(rawPassword, passwordHash);
    }
}
