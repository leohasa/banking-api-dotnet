using Banking.Accounts.Contracts;
using Banking.Customers.Contracts;
using Banking.Notifications.Core.Events;
using Banking.Notifications.Core.Ports.Out;
using Banking.Notifications.Domain;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Banking.Tests.Notifications;

public class NotificationListenersTests
{
    private readonly INotificationRepository notifications = Substitute.For<INotificationRepository>();
    private readonly IEmailSender emailSender = Substitute.For<IEmailSender>();
    private readonly ICustomerLookup customers = Substitute.For<ICustomerLookup>();
    private readonly List<NotificationStatus> savedStatuses = [];

    public NotificationListenersTests()
    {
        notifications.SaveAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var n = call.Arg<Notification>();
                savedStatuses.Add(n.Status);
                return new Notification(1, n.Recipient, n.Kind, n.Status, n.Attempts, n.CreatedAt);
            });
    }

    [Test]
    public async Task RecordsAndSendsTransferNotificationToSourceHolder()
    {
        customers.FindSummaryByIdAsync(42, Arg.Any<CancellationToken>())
            .Returns(new CustomerSummary(42, "Ana Lopez", "ana@example.test"));
        var listener = CreateListener();

        await listener.OnAsync(
            new TransferCompleted(10, 20, 42, 120.5m, new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc)),
            CancellationToken.None);

        await emailSender.Received(1).SendAsync(
            "ana@example.test",
            "Transferencia realizada",
            "Transferencia de 120.50 desde la cuenta 10 hacia la cuenta 20.",
            Arg.Any<CancellationToken>());
        await Assert.That(savedStatuses).IsEquivalentTo([NotificationStatus.Pending, NotificationStatus.Sent]);
        await notifications.Received(1).SaveAsync(
            Arg.Is<Notification>(n => n.Recipient == "ana@example.test" && n.Kind == "TRANSFERENCIA"
                && n.Status == NotificationStatus.Sent && n.Attempts == 1),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task RecordsFailedTransferNotificationWhenEmailSenderFails()
    {
        customers.FindSummaryByIdAsync(42, Arg.Any<CancellationToken>())
            .Returns(new CustomerSummary(42, "Ana Lopez", "ana@example.test"));
        emailSender.SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("SMTP unavailable"));
        var listener = CreateListener();

        await listener.OnAsync(
            new TransferCompleted(10, 20, 42, 25m, new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc)),
            CancellationToken.None);

        await Assert.That(savedStatuses).IsEquivalentTo([NotificationStatus.Pending, NotificationStatus.Failed]);
        await notifications.Received(1).SaveAsync(
            Arg.Is<Notification>(n => n.Recipient == "ana@example.test" && n.Kind == "TRANSFERENCIA"
                && n.Status == NotificationStatus.Failed && n.Attempts == 1),
            Arg.Any<CancellationToken>());
    }

    private NotificationListeners CreateListener() =>
        new(notifications, emailSender, customers, TimeProvider.System, NullLogger<NotificationListeners>.Instance);
}
