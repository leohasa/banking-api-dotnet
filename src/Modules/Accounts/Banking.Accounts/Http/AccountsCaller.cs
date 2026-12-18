using System.Globalization;
using System.Security.Claims;

namespace Banking.Accounts.Http;

internal static class AccountsCaller
{
    public static long? CustomerId(ClaimsPrincipal caller) =>
        caller.IsInRole("CUSTOMER") &&
        long.TryParse(caller.FindFirst("customer_id")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) &&
        id > 0
            ? id
            : null;
}
