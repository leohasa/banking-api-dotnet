using Banking.Accounts.Domain;

namespace Banking.Accounts.Infrastructure.Persistence;

internal sealed class MovementRecord
{
    public long Id { get; set; }
    public Guid TransferId { get; set; }
    public long AccountId { get; set; }
    public MovementType Type { get; set; }
    public decimal Amount { get; set; }
    public DateTime OccurredAt { get; set; }
}
