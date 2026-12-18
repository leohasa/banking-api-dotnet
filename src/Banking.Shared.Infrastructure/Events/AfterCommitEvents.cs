using Banking.Shared.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Banking.Shared.Infrastructure.Events;

/// <summary>
/// Scoped buffer of published events. AfterCommitEventsInterceptor dispatches it when a module
/// transaction commits and discards it on rollback, like @TransactionalEventListener (AFTER_COMMIT).
/// </summary>
public sealed class AfterCommitEvents(IServiceProvider services, ILogger<AfterCommitEvents> logger) : IEventPublisher
{
    private readonly List<object> pending = [];

    public void Publish(object @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        pending.Add(@event);
    }

    internal void Discard() => pending.Clear();

    internal async Task DispatchAsync()
    {
        // Snapshot first: a listener commits its own transaction, which re-enters this method.
        var batch = pending.ToArray();
        pending.Clear();
        foreach (var @event in batch)
        {
            await NotifyListenersAsync(@event);
        }
    }

    private async Task NotifyListenersAsync(object @event)
    {
        var listenerType = typeof(IEventListener<>).MakeGenericType(@event.GetType());
        var onAsync = listenerType.GetMethod(nameof(IEventListener<object>.OnAsync))!;
        foreach (var listener in services.GetServices(listenerType))
        {
            try
            {
                // The publisher's work is already committed: the request token must not cancel listeners.
                await (Task)onAsync.Invoke(listener, [@event, CancellationToken.None])!;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Listener {Listener} failed handling {Event}",
                    listener!.GetType().Name, @event.GetType().Name);
            }
        }
    }
}
