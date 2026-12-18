using Banking.Customers.Domain;
using Riok.Mapperly.Abstractions;

namespace Banking.Customers.Infrastructure.Persistence;

[Mapper]
internal static partial class CustomerPersistenceMapper
{
    public static partial CustomerRecord ToRecord(Customer customer);

    public static partial Customer ToDomain(CustomerRecord record);

    // A new customer has no id yet: 0 lets the identity column generate it.
    private static long ToKey(long? id) => id ?? 0;
}
