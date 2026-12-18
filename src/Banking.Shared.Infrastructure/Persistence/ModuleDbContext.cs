using Banking.Shared.Infrastructure.Events;
using Banking.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Banking.Shared.Infrastructure.Persistence;

/// <summary>Base DbContext of every module: one context per module, all on the same database.</summary>
public abstract class ModuleDbContext(DbContextOptions options, AfterCommitEvents afterCommit)
    : DbContext(options), IUnitOfWork
{
    internal AfterCommitEvents AfterCommit { get; } = afterCommit;

    public async Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
        new EfTransaction(await Database.BeginTransactionAsync(cancellationToken), AfterCommit);

    private sealed class EfTransaction(IDbContextTransaction transaction, AfterCommitEvents events) : ITransaction
    {
        private bool committed;

        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            await transaction.CommitAsync(cancellationToken);
            committed = true;
        }

        public async ValueTask DisposeAsync()
        {
            if (!committed)
            {
                events.Discard();   // disposing without Commit rolls back without raising RolledBack
            }
            await transaction.DisposeAsync();
        }
    }
}
