using System.Globalization;
using Banking.Accounts.Contracts;
using Banking.Customers.Contracts;
using Banking.Notifications.Core.Ports.Out;
using Banking.Notifications.Domain;
using Banking.Shared.Events;
using Microsoft.Extensions.Logging;

namespace Banking.Notifications.Core.Events;

/// <summary>
/// Subscribers: they act after the original operation commits. A failed send is recorded
/// as Failed and undoes nothing.
/// </summary>
internal sealed class NotificationListeners(
    INotificationRepository notifications, IEmailSender emailSender, ICustomerLookup customers,
    TimeProvider clock, ILogger<NotificationListeners> logger)
    : IEventListener<CustomerRegistered>, IEventListener<TransferCompleted>
{
    public Task OnAsync(CustomerRegistered @event, CancellationToken cancellationToken) =>
        NotifyAsync(@event.Email, "BIENVENIDA", "Bienvenida", "Su registro en el banco se completó.", cancellationToken);

    public async Task OnAsync(TransferCompleted @event, CancellationToken cancellationToken)
    {
        var customer = await customers.FindSummaryByIdAsync(@event.HolderId, cancellationToken)
            ?? throw new InvalidOperationException($"Customer {@event.HolderId} not found for transfer notification.");
        var body = string.Create(CultureInfo.InvariantCulture,
            $"Transferencia de {@event.Amount:0.00} desde la cuenta {@event.SourceAccountId} hacia la cuenta {@event.TargetAccountId}.");
        await NotifyAsync(customer.Email, "TRANSFERENCIA", "Transferencia realizada", body, cancellationToken);
    }

    private async Task NotifyAsync(string to, string kind, string subject, string body, CancellationToken cancellationToken)
    {
        // Saved as Pending first: if the process stops while sending, the record still exists.
        var notification = await notifications.SaveAsync(Notification.Pending(to, kind, clock.GetUtcNow()), cancellationToken);
        try
        {
            await emailSender.SendAsync(to, subject, body, cancellationToken);
            notification.MarkSent();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Email for notification {NotificationId} failed", notification.Id);
            notification.MarkFailed();
        }
        await notifications.SaveAsync(notification, cancellationToken);
    }
}
