using Banking.Accounts.Domain;
using Riok.Mapperly.Abstractions;

namespace Banking.Accounts.Infrastructure.Persistence;

[Mapper]
internal static partial class MovementPersistenceMapper
{
    [MapperIgnoreTarget(nameof(MovementRecord.Id))]
    public static partial MovementRecord ToRecord(Movement movement);

    private static decimal ToDecimal(Money money) => money.Amount;
}
