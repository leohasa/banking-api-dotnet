using Banking.Notifications.Domain;

namespace Banking.Notifications.Infrastructure.Persistence;

internal sealed class NotificationRecord
{
    public long Id { get; set; }
    public required string Recipient { get; set; }
    public required string Kind { get; set; }
    public NotificationStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
