namespace Banking.Accounts.Domain;

internal sealed class Account(long? id, long customerId, AccountType type, Money balance)
{
    public Account(long customerId, AccountType type) : this(null, customerId, type, new Money(0m)) { }

    public long? Id { get; } = id;
    public long CustomerId { get; } = customerId;
    public AccountType Type { get; } = type;
    public Money Balance { get; private set; } = balance;

    public void Withdraw(Money amount)
    {
        RequirePositive(amount);
        if (amount.Amount > Balance.Amount)
            throw new InsufficientFundsException();

        Balance = new Money(Balance.Amount - amount.Amount);
    }

    public void Deposit(Money amount)
    {
        RequirePositive(amount);
        Balance = new Money(Balance.Amount + amount.Amount);
    }

    private static void RequirePositive(Money amount)
    {
        if (amount.Amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount), "El monto debe ser mayor que cero");
    }
}
