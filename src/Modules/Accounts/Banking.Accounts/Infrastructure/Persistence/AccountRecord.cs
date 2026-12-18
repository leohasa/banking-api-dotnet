using Banking.Accounts.Domain;

namespace Banking.Accounts.Infrastructure.Persistence;

internal sealed class AccountRecord
{
    public long Id { get; set; }
    public long CustomerId { get; set; }
    public AccountType Type { get; set; }
    public decimal Balance { get; set; }
}
