using Banking.Notifications.Domain;
using Riok.Mapperly.Abstractions;

namespace Banking.Notifications.Infrastructure.Persistence;

[Mapper]
internal static partial class NotificationPersistenceMapper
{
    public static partial NotificationRecord ToRecord(Notification notification);

    public static partial Notification ToDomain(NotificationRecord record);

    private static long ToKey(long? id) => id ?? 0;
}
