using Banking.Identity.Domain;
using Riok.Mapperly.Abstractions;

namespace Banking.Identity.Infrastructure.Persistence;

[Mapper]
internal static partial class AppUserPersistenceMapper
{
    public static partial AppUser ToDomain(AppUserRecord record);
}
