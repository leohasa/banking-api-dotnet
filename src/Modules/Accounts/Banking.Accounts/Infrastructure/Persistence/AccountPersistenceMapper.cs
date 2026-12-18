using Banking.Accounts.Domain;
using Riok.Mapperly.Abstractions;

namespace Banking.Accounts.Infrastructure.Persistence;

[Mapper]
internal static partial class AccountPersistenceMapper
{
    public static partial AccountRecord ToRecord(Account account);

    public static partial Account ToDomain(AccountRecord record);

    private static long ToKey(long? id) => id ?? 0;
    private static decimal ToDecimal(Money money) => money.Amount;
    private static Money ToMoney(decimal amount) => new(amount);
}
