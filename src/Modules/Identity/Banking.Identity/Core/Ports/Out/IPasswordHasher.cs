namespace Banking.Identity.Core.Ports.Out;

/// <summary>Passwords are never stored in plain text: only their adaptive hash (BCrypt in the adapter).</summary>
internal interface IPasswordHasher
{
    /// <summary>
    /// passwordHash is null when the user does not exist: the adapter still hashes against a dummy value
    /// and returns false so response timing does not reveal existing usernames.
    /// </summary>
    bool Matches(string rawPassword, string? passwordHash);
}
