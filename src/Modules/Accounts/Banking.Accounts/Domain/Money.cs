namespace Banking.Accounts.Domain;

internal readonly record struct Money
{
    public Money(decimal amount)
    {
        if (amount < 0m)
            throw new ArgumentOutOfRangeException(nameof(amount), "Un monto no puede ser negativo");
        if (decimal.Round(amount, 2) != amount)
            throw new ArgumentOutOfRangeException(nameof(amount), "Un monto tiene como máximo dos decimales");

        Amount = amount;
    }

    public decimal Amount { get; }
}
