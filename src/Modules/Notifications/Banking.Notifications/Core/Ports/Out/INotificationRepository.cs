using Banking.Notifications.Domain;

namespace Banking.Notifications.Core.Ports.Out;

internal interface INotificationRepository
{
    Task<Notification> SaveAsync(Notification notification, CancellationToken cancellationToken);
}
