using Banking.Accounts.Domain;

namespace Banking.Accounts.Core.Ports.Out;

internal interface IAccountRepository
{
    Task<Account> SaveAsync(Account account, CancellationToken ct);
    Task<IReadOnlyList<Account>> LockForTransferAsync(long sourceId, long targetId, CancellationToken ct);
}
