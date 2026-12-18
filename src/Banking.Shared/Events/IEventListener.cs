namespace Banking.Shared.Events;

/// <summary>
/// Subscriber of an event. It runs after the publisher's transaction commits, in its own unit of work;
/// a failure is logged and never undoes the operation that published the event.
/// </summary>
public interface IEventListener<in TEvent>
{
    Task OnAsync(TEvent @event, CancellationToken cancellationToken);
}
