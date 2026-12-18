namespace Banking.Notifications.Domain;

/// <summary>Record of a notice: to whom, for which operation, in which state and how many attempts.</summary>
internal sealed class Notification(
    long? id, string recipient, string kind, NotificationStatus status, int attempts, DateTimeOffset createdAt)
{
    public long? Id { get; } = id;
    public string Recipient { get; } = recipient;
    public string Kind { get; } = kind;
    public NotificationStatus Status { get; private set; } = status;
    public int Attempts { get; private set; } = attempts;
    public DateTimeOffset CreatedAt { get; } = createdAt;

    public static Notification Pending(string recipient, string kind, DateTimeOffset now) =>
        new(null, recipient, kind, NotificationStatus.Pending, 0, now);

    public void MarkSent()
    {
        Attempts++;
        Status = NotificationStatus.Sent;
    }

    public void MarkFailed()
    {
        Attempts++;
        Status = NotificationStatus.Failed;
    }
}

internal enum NotificationStatus
{
    Pending,
    Sent,
    Failed,
}
