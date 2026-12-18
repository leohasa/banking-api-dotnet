using Banking.Accounts.Core.Ports.Out;
using Banking.Accounts.Domain;
using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence;

internal sealed class AccountPersistenceAdapter(AccountsDbContext db) : IAccountRepository
{
    public async Task<Account> SaveAsync(Account account, CancellationToken ct)
    {
        var record = AccountPersistenceMapper.ToRecord(account);
        if (record.Id == 0)
            db.Accounts.Add(record);
        else
            db.Accounts.Update(record);
        try
        {
            await db.SaveChangesAsync(ct);
            return AccountPersistenceMapper.ToDomain(record);
        }
        finally
        {
            db.Entry(record).State = EntityState.Detached;
        }
    }

    public async Task<IReadOnlyList<Account>> LockForTransferAsync(long sourceId, long targetId, CancellationToken ct)
    {
        // Lock both rows in ID order, including when simultaneous transfers go in opposite directions.
        var locked = await db.Accounts.FromSql($"""
            SELECT id, customer_id, account_type, balance FROM accounts
            WHERE id IN ({sourceId}, {targetId}) ORDER BY id FOR UPDATE
            """).AsNoTracking().ToListAsync(ct);
        return locked.ConvertAll(AccountPersistenceMapper.ToDomain);
    }
}
