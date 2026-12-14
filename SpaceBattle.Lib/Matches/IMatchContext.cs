using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Configuration;

namespace SpaceBattle.Lib.Matches;

public interface IMatchContext
{
    IMatchStore Store { get; }

    IMatchTimer Timer { get; }

    IMatchServerAllocator Allocator { get; }

    IEventBus Events { get; }

    ICommandFactory Factory { get; }

    GameRules Rules { get; }
}

public sealed class MatchContext : IMatchContext
{
    public MatchContext(
        IMatchStore store,
        IMatchTimer timer,
        IMatchServerAllocator allocator,
        IEventBus events,
        ICommandFactory factory,
        GameRules rules)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(timer);
        ArgumentNullException.ThrowIfNull(allocator);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(rules);

        Store = store;
        Timer = timer;
        Allocator = allocator;
        Events = events;
        Factory = factory;
        Rules = rules;
    }

    public IMatchStore Store { get; }

    public IMatchTimer Timer { get; }

    public IMatchServerAllocator Allocator { get; }

    public IEventBus Events { get; }

    public ICommandFactory Factory { get; }

    public GameRules Rules { get; }
}
