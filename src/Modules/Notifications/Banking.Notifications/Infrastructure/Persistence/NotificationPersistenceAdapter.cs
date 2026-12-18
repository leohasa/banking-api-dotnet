using Banking.Notifications.Core.Ports.Out;
using Banking.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace Banking.Notifications.Infrastructure.Persistence;

internal sealed class NotificationPersistenceAdapter(NotificationsDbContext db) : INotificationRepository
{
    public async Task<Notification> SaveAsync(Notification notification, CancellationToken cancellationToken)
    {
        var record = NotificationPersistenceMapper.ToRecord(notification);
        if (record.Id == 0)
        {
            db.Notifications.Add(record);
        }
        else
        {
            db.Notifications.Update(record);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            db.Entry(record).State = EntityState.Detached;
        }
        return NotificationPersistenceMapper.ToDomain(record);
    }
}
