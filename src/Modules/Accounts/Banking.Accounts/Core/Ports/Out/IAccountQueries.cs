using Banking.Accounts.Core.ReadModel;

namespace Banking.Accounts.Core.Ports.Out;

internal interface IAccountQueries
{
    Task<IReadOnlyList<AccountDetails>> ListByCustomerAsync(long customerId, CancellationToken ct);
    Task<bool> ExistsAsync(long id, CancellationToken ct);
    Task<bool> IsOwnedByAsync(long id, long customerId, CancellationToken ct);
}
