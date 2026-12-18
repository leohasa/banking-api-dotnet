namespace Banking.Notifications.Infrastructure.Email;

/// <summary>A full email address is personal data: logs only get it masked.</summary>
internal static class RecipientMask
{
    // ana.lopez@example.com -> a***@example.com
    public static string Mask(string? email)
    {
        var at = email?.IndexOf('@') ?? -1;
        return at <= 0 ? "***" : $"{email![0]}***{email[at..]}";
    }
}
