using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Lib.Server;

public enum ServerNodeState
{
    Available,
    Draining,
    Unavailable,
    Stopped
}

public interface IServerNode
{
    string Id { get; }
}

public interface IServerMatchMigrator
{
    ICommandFactory Factory { get; }

    void Publish(IEvent domainEvent);

    void Pause(string matchId);

    void Migrate(string matchId, string sourceNodeId, string targetNodeId);

    void Resume(string matchId, string targetNodeId);

    void Abort(string matchId, string reason);
}

public interface IServerLifecycle
{
    bool MigrateMatch(string matchId, string sourceNodeId, IServerMatchMigrator migrator);

    bool BeginDrain(string serverId);

    bool Stop(string serverId, IServerMatchMigrator migrator);

    bool MarkUnavailable(string serverId, IServerMatchMigrator migrator);

    bool StopImmediately(string serverId, IServerMatchMigrator migrator);

    ServerNodeState GetState(string serverId);
}

public interface IServerEvent
{
    string ServerId { get; }
}

public sealed record ServerDrainRequested(string ServerId) : IServerEvent;

public sealed record ServerUnavailable(string ServerId) : IServerEvent;

public sealed record ServerStopped(string ServerId) : IServerEvent;

public interface IServerEventBus
{
    void Publish(IServerEvent serverEvent);
}

public interface IServerLifecycleContext
{
    IServerLifecycle Lifecycle { get; }

    IServerMatchMigrator Migrator { get; }

    IServerEventBus Events { get; }

    void ScheduleUnavailable(IServerNode server);

    void CancelUnavailable(IServerNode server);
}

public sealed class ServerLifecycleContext : IServerLifecycleContext
{
    private readonly IScheduler _scheduler;
    private readonly TimeSpan _unavailableAfter;
    private readonly Dictionary<string, ICommand> _timeouts = new(StringComparer.Ordinal);

    public ServerLifecycleContext(
        IServerLifecycle lifecycle,
        IServerMatchMigrator migrator,
        IServerEventBus events,
        IScheduler scheduler,
        TimeSpan unavailableAfter)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(migrator);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(scheduler);
        if (unavailableAfter <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(unavailableAfter), "Timeout must be positive.");

        Lifecycle = lifecycle;
        Migrator = migrator;
        Events = events;
        _scheduler = scheduler;
        _unavailableAfter = unavailableAfter;
    }

    public IServerLifecycle Lifecycle { get; }

    public IServerMatchMigrator Migrator { get; }

    public IServerEventBus Events { get; }

    public void ScheduleUnavailable(IServerNode server)
    {
        ArgumentNullException.ThrowIfNull(server);
        CancelUnavailable(server);
        var command = new UnavailableTimeoutCommand(server, this);
        _timeouts.Add(server.Id, command);
        _scheduler.Schedule(_unavailableAfter, command);
    }

    public void CancelUnavailable(IServerNode server)
    {
        ArgumentNullException.ThrowIfNull(server);
        if (_timeouts.Remove(server.Id, out var command))
            _scheduler.Cancel(command);
    }

    private sealed class UnavailableTimeoutCommand : ICommand
    {
        private readonly IServerNode _server;
        private readonly IServerLifecycleContext _context;

        public UnavailableTimeoutCommand(IServerNode server, IServerLifecycleContext context)
        {
            _server = server;
            _context = context;
        }

        public void Execute() => new MarkServerUnavailableCommand(_server, _context).Execute();
    }
}

public sealed class BeginServerDrainCommand : ICommand
{
    private readonly IServerNode _server;
    private readonly IServerLifecycleContext _context;

    public BeginServerDrainCommand(IServerNode server, IServerLifecycleContext context)
    {
        _server = server ?? throw new ArgumentNullException(nameof(server));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (!_context.Lifecycle.BeginDrain(_server.Id))
            return;

        _context.ScheduleUnavailable(_server);
        _context.Events.Publish(new ServerDrainRequested(_server.Id));
    }
}

public sealed class StopServerCommand : ICommand
{
    private readonly IServerNode _server;
    private readonly IServerLifecycleContext _context;

    public StopServerCommand(IServerNode server, IServerLifecycleContext context)
    {
        _server = server ?? throw new ArgumentNullException(nameof(server));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (!_context.Lifecycle.Stop(_server.Id, _context.Migrator))
            return;

        _context.CancelUnavailable(_server);
        _context.Events.Publish(new ServerStopped(_server.Id));
    }
}

public sealed class MarkServerUnavailableCommand : ICommand
{
    private readonly IServerNode _server;
    private readonly IServerLifecycleContext _context;

    public MarkServerUnavailableCommand(IServerNode server, IServerLifecycleContext context)
    {
        _server = server ?? throw new ArgumentNullException(nameof(server));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (!_context.Lifecycle.MarkUnavailable(_server.Id, _context.Migrator))
            return;

        _context.CancelUnavailable(_server);
        _context.Events.Publish(new ServerUnavailable(_server.Id));
    }
}

public sealed class StopServerImmediatelyCommand : ICommand
{
    private readonly IServerNode _server;
    private readonly IServerLifecycleContext _context;

    public StopServerImmediatelyCommand(IServerNode server, IServerLifecycleContext context)
    {
        _server = server ?? throw new ArgumentNullException(nameof(server));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (!_context.Lifecycle.StopImmediately(_server.Id, _context.Migrator))
            return;

        _context.CancelUnavailable(_server);
        _context.Events.Publish(new ServerStopped(_server.Id));
    }
}
