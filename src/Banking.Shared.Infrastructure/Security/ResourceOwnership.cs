using System.Globalization;
using System.Security.Claims;

namespace Banking.Shared.Infrastructure.Security;

/// <summary>
/// Ownership rules: a TELLER can access customer and account resources; a CUSTOMER can only access
/// their own customer id (from the customer_id claim) and their own accounts (via IAccountOwnershipLookup).
/// </summary>
public sealed class ResourceOwnership(IAccountOwnershipLookup? accountOwnership = null)
{
    public bool IsTeller(ClaimsPrincipal? caller) => HasRole(caller, "TELLER");

    public long? CustomerIdOf(ClaimsPrincipal? caller)
    {
        if (!HasRole(caller, "CUSTOMER"))
        {
            return null;
        }

        var raw = caller?.FindFirst("customer_id")?.Value;
        return long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
    }

    public bool OwnsCustomer(ClaimsPrincipal? caller, long customerId) =>
        CustomerIdOf(caller) is { } own && own == customerId;

    public bool OwnsCustomer(ClaimsPrincipal? caller, string? customerId) =>
        long.TryParse(customerId, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
        && OwnsCustomer(caller, parsed);

    public bool CanAccessCustomer(ClaimsPrincipal? caller, long customerId) =>
        IsTeller(caller) || OwnsCustomer(caller, customerId);

    public bool CanAccessCustomer(ClaimsPrincipal? caller, string? customerId) =>
        IsTeller(caller) || OwnsCustomer(caller, customerId);

    public Task<bool> OwnsAccountAsync(ClaimsPrincipal? caller, long accountId, CancellationToken cancellationToken)
    {
        if (accountOwnership is null || CustomerIdOf(caller) is not { } own)
        {
            return Task.FromResult(false);
        }

        return accountOwnership.CustomerOwnsAccountAsync(own, accountId, cancellationToken);
    }

    public Task<bool> OwnsAccountAsync(ClaimsPrincipal? caller, string? accountId, CancellationToken cancellationToken)
    {
        if (!long.TryParse(accountId, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
        {
            return Task.FromResult(false);
        }

        return OwnsAccountAsync(caller, parsed, cancellationToken);
    }

    public async Task<bool> CanAccessAccountAsync(ClaimsPrincipal? caller, long accountId, CancellationToken cancellationToken) =>
        IsTeller(caller) || await OwnsAccountAsync(caller, accountId, cancellationToken);

    public async Task<bool> CanAccessAccountAsync(ClaimsPrincipal? caller, string? accountId, CancellationToken cancellationToken) =>
        IsTeller(caller) || await OwnsAccountAsync(caller, accountId, cancellationToken);

    private static bool HasRole(ClaimsPrincipal? caller, string role) =>
        caller?.Identity?.IsAuthenticated == true && caller.IsInRole(role);
}
