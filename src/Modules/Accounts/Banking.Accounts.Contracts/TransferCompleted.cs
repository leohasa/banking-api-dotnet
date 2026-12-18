namespace Banking.Accounts.Contracts;

public sealed record TransferCompleted(
    long SourceAccountId, long TargetAccountId, long HolderId, decimal Amount, DateTime OccurredAt);
