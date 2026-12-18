namespace Banking.Customers.Core;

/// <summary>Normalization shared by the use cases that receive a name and an email.</summary>
internal static class CustomerInputNormalizer
{
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static string NormalizeName(string name) => name.Trim();
}
