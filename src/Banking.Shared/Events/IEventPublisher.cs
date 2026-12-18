namespace Banking.Shared.Events;

/// <summary>
/// Output port used by use cases to announce a fact. The publisher does not know the listeners:
/// they run only after the surrounding transaction commits (see AfterCommitEvents).
/// </summary>
public interface IEventPublisher
{
    void Publish(object @event);
}
