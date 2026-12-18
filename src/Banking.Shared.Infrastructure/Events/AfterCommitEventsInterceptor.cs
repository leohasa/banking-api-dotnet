using System.Data.Common;
using Banking.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Banking.Shared.Infrastructure.Events;

/// <summary>
/// Dispatches the events published during a transaction only after it commits.
/// It hooks the transaction and not SaveChanges: inside an explicit transaction, SavedChanges runs
/// before the commit, so a later rollback would leave listeners acting on data that never existed.
/// </summary>
public sealed class AfterCommitEventsInterceptor : DbTransactionInterceptor
{
    public override async Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is ModuleDbContext context)
        {
            await context.AfterCommit.DispatchAsync();
        }
    }

    public override Task TransactionRolledBackAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        (eventData.Context as ModuleDbContext)?.AfterCommit.Discard();
        return Task.CompletedTask;
    }
}
