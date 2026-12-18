namespace Banking.Shared.Infrastructure.Security;

/// <summary>
/// Port implemented by the Accounts module so resource-ownership checks stay decoupled
/// from Accounts internals.
/// </summary>
public interface IAccountOwnershipLookup
{
    Task<bool> CustomerOwnsAccountAsync(long customerId, long accountId, CancellationToken cancellationToken);
}

/// <summary>Fail-closed default used until the Accounts module registers a real lookup.</summary>
public sealed class NullAccountOwnershipLookup : IAccountOwnershipLookup
{
    public Task<bool> CustomerOwnsAccountAsync(long customerId, long accountId, CancellationToken cancellationToken) =>
        Task.FromResult(false);
}
