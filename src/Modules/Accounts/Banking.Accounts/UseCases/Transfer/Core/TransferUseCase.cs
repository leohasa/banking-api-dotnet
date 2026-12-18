using Banking.Accounts.Contracts;
using Banking.Accounts.Core.Exceptions;
using Banking.Accounts.Core.Ports.Out;
using Banking.Accounts.Domain;
using Banking.Shared.Events;
using Microsoft.Extensions.Logging;

namespace Banking.Accounts.UseCases.Transfer.Core;

internal sealed record TransferCommand(long SourceAccountId, long TargetAccountId, decimal Amount);

internal sealed record TransferResult(Guid TransferId, long SourceAccountId, decimal SourceBalance,
    long TargetAccountId, decimal TargetBalance, decimal Amount, DateTime OccurredAt);

internal interface IMovementRepository
{
    Task SavePairAsync(Movement debit, Movement credit, CancellationToken ct);
}

internal sealed class TransferUseCase(IAccountRepository accounts, IMovementRepository movements,
    IAccountsUnitOfWork unitOfWork, IEventPublisher events, ILogger<TransferUseCase> logger)
{
    public async Task<TransferResult> ExecuteAsync(TransferCommand command, CancellationToken ct)
    {
        await using var tx = await unitOfWork.BeginTransactionAsync(ct);
        var locked = await accounts.LockForTransferAsync(command.SourceAccountId, command.TargetAccountId, ct);
        var source = Find(locked, command.SourceAccountId);
        var target = Find(locked, command.TargetAccountId);
        var amount = new Money(command.Amount);

        source.Withdraw(amount);
        target.Deposit(amount);
        var transferId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var occurredAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));

        await accounts.SaveAsync(source, ct);
        await accounts.SaveAsync(target, ct);
        await movements.SavePairAsync(
            new Movement(transferId, command.SourceAccountId, MovementType.DEBIT, amount, occurredAt),
            new Movement(transferId, command.TargetAccountId, MovementType.CREDIT, amount, occurredAt), ct);
        events.Publish(new TransferCompleted(command.SourceAccountId, command.TargetAccountId,
            source.CustomerId, amount.Amount, occurredAt));
        await tx.CommitAsync(ct);

        logger.LogInformation("Transfer {TransferId} from account {SourceAccountId} to {TargetAccountId} for {Amount}",
            transferId, command.SourceAccountId, command.TargetAccountId, amount.Amount);
        return new TransferResult(transferId, command.SourceAccountId, source.Balance.Amount,
            command.TargetAccountId, target.Balance.Amount, amount.Amount, occurredAt);
    }

    private static Account Find(IReadOnlyList<Account> accounts, long id) =>
        accounts.FirstOrDefault(account => account.Id == id) ?? throw new AccountNotFoundException();
}
