namespace SpaceBattle.Lib.Matches;

public interface IEventHandler
{
    void Handle(IEvent domainEvent);
}

public interface IEventBus
{
    void Subscribe<TEvent>(IEventHandler handler) where TEvent : IEvent;

    void Publish(IEvent domainEvent);
}

public sealed class EventBus : IEventBus
{
    private readonly Dictionary<Type, List<IEventHandler>> _handlers = new();

    public void Subscribe<TEvent>(IEventHandler handler) where TEvent : IEvent
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (!_handlers.TryGetValue(typeof(TEvent), out var list))
        {
            list = new List<IEventHandler>();
            _handlers[typeof(TEvent)] = list;
        }

        list.Add(handler);
    }

    public void Publish(IEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        if (!_handlers.TryGetValue(domainEvent.GetType(), out var list))
            return;

        foreach (var handler in list)
            handler.Handle(domainEvent);
    }
}
