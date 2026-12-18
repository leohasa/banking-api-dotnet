namespace Banking.Accounts.Domain;

internal enum MovementType
{
    DEBIT,
    CREDIT,
}

internal sealed record Movement(Guid TransferId, long AccountId, MovementType Type, Money Amount, DateTime OccurredAt);
