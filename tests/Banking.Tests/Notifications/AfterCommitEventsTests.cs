using Banking.Customers.Contracts;
using Banking.Customers.Core.Ports.Out;
using Banking.Shared.Events;
using Banking.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Tests.Notifications;

/// <summary>The interceptor runs listeners only after the publisher's transaction commits.</summary>
[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class AfterCommitEventsTests(BankingApiFactory api)
{
    [Test]
    public async Task RunsListenersOnlyAfterCommit()
    {
        var email = UniqueEmail.For("ana.commit");
        await using var scope = api.Services.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICustomersUnitOfWork>();
        var events = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        await using (var transaction = await unitOfWork.BeginTransactionAsync(CancellationToken.None))
        {
            events.Publish(new CustomerRegistered(1, email));
            await Assert.That(await api.Database.NotificationsAsync(email, "BIENVENIDA")).IsEmpty();

            await transaction.CommitAsync(CancellationToken.None);
        }

        await Assert.That(await api.Database.NotificationsAsync(email, "BIENVENIDA")).IsEquivalentTo(["ENVIADA/1"]);
    }

    [Test]
    public async Task DiscardsEventsWhenTransactionIsNotCommitted()
    {
        var email = UniqueEmail.For("luis.rollback");
        await using var scope = api.Services.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICustomersUnitOfWork>();
        var events = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        await using (await unitOfWork.BeginTransactionAsync(CancellationToken.None))
        {
            events.Publish(new CustomerRegistered(1, email));
        }
        // A later commit in the same scope must not deliver the discarded event.
        await using (var next = await unitOfWork.BeginTransactionAsync(CancellationToken.None))
        {
            await next.CommitAsync(CancellationToken.None);
        }

        await Assert.That(await api.Database.NotificationsAsync(email, "BIENVENIDA")).IsEmpty();
    }
}
