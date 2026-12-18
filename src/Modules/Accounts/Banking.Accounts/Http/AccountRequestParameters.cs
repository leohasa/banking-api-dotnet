using System.Globalization;

namespace Banking.Accounts.Http;

internal static class AccountRequestParameters
{
    public static bool IsId(string? value) =>
        long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _);

    public static long ParseId(string? value) =>
        long.Parse(value!, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);

    public static bool IsDate(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    public static DateOnly ParseDate(string? value) => DateOnly.ParseExact(value!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
