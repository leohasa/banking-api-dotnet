using Banking.Accounts.Domain;
using Banking.Accounts.UseCases.Transfer.Core;
using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence;

internal sealed class MovementPersistenceAdapter(AccountsDbContext db) : IMovementRepository
{
    public async Task SavePairAsync(Movement debit, Movement credit, CancellationToken ct)
    {
        var debitRecord = MovementPersistenceMapper.ToRecord(debit);
        var creditRecord = MovementPersistenceMapper.ToRecord(credit);
        db.Movements.AddRange(debitRecord, creditRecord);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        finally
        {
            db.Entry(debitRecord).State = EntityState.Detached;
            db.Entry(creditRecord).State = EntityState.Detached;
        }
    }
}
