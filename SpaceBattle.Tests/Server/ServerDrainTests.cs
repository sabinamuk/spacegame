using Moq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Tests.Runtime;
using SpaceBattle.Tests.Simulation;

namespace SpaceBattle.Tests.Server;

public class ServerDrainTests
{
    private static readonly CommandExecutor Executor = new(new RecordingErrorHandler());

    [Fact]
    public void Begin_drain_rejects_new_allocations_and_repeated_requests_are_idempotent()
    {
        var cluster = Cluster();
        var node = cluster.Nodes[0];
        cluster.Pool.TryAllocate(Slot("existing"));
        var context = Context(cluster.Pool, new RecordingMigrator(), cluster.Scheduler, cluster.Events);

        new BeginServerDrainCommand(node, context).Execute();
        new BeginServerDrainCommand(node, context).Execute();

        Assert.Equal(ServerNodeState.Draining, cluster.Pool.GetState(node.Id));
        Assert.Equal("B", cluster.Pool.TryAllocate(Slot("new")));
        var router = new MessageRouter("A", cluster.Pool, new InProcessTransport(cluster.Pool));
        Assert.Equal(RoutingResult.MatchNotFound, router.Route("existing", new EmptyCommand()));
        Assert.Single(cluster.Events.Published);
        Assert.IsType<ServerDrainRequested>(cluster.Events.Published[0]);
        Assert.Equal(1, cluster.Scheduler.Pending);
    }

    [Fact]
    public void Stop_server_migrates_all_started_matches_with_snapshots_and_releases_source_slots()
    {
        var feature = new GameplayFeature();
        var sourceWorker = Worker();
        var targetWorker = Worker();
        var nodes = Nodes(sourceWorker, targetWorker);
        var pool = new ServerPool(nodes, new PreferFirstAvailable());
        var first = feature.StartMatch("m1", "p1", "p2");
        var second = feature.StartMatch("m2", "p1", "p2");
        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        var ship = feature.Gameplay.CreateShip(first.Id, "p1", 3, 4, 1, feature.Rules);
        ship.Hp = 63;
        pool.TryAllocate(Slot(first.Id));
        pool.TryAllocate(Slot(second.Id));
        var scheduler = new VirtualScheduler();
        var events = new RecordingServerEventBus();
        var context = Context(pool, new SnapshotServerMatchMigrator(feature.Context), scheduler, events);

        new BeginServerDrainCommand(nodes[0], context).Execute();
        new StopServerCommand(nodes[0], context).Execute();

        Assert.Equal(ServerNodeState.Stopped, pool.GetState("A"));
        Assert.Empty(pool.GetMatches("A"));
        Assert.Equal(new[] { "m1", "m2" }, pool.GetMatches("B"));
        Assert.Equal(0, sourceWorker.SlotCount);
        Assert.Equal(2, targetWorker.SlotCount);
        Assert.Equal("B", pool.FindHost("m1"));
        Assert.Equal("B", pool.FindHost("m2"));
        Assert.Equal("B", first.ServerId);
        Assert.Equal("B", feature.Match.Store.GetStatus(first.Id).ServerId);
        Assert.Equal(0, scheduler.Pending);
        Assert.Equal(8, feature.Match.Scheduler.Pending);
        Assert.Equal(2, feature.Snapshots.Get("m1").Tick);
        Assert.Equal(2, feature.Snapshots.Get("m2").Tick);
        Assert.Equal(63, Assert.Single(feature.Gameplay.GetShips("m1")).Hp);
        Assert.Equal(2, feature.Gameplay.GetTick("m1"));
        Assert.Equal(2, events.Published.Count);
        Assert.IsType<ServerDrainRequested>(events.Published[0]);
        Assert.IsType<ServerStopped>(events.Published[1]);
    }

    [Fact]
    public void Stop_moves_allocated_match_without_creating_a_gameplay_snapshot()
    {
        var feature = new GameplayFeature();
        var nodes = Nodes(Worker(), Worker());
        var pool = new ServerPool(nodes, new PreferFirstAvailable());
        var match = feature.Match.CreateMatch("waiting", "p1", "p2");
        pool.TryAllocate(Slot(match.Id));
        var context = Context(pool, new SnapshotServerMatchMigrator(feature.Context),
            new VirtualScheduler(), new RecordingServerEventBus());

        new StopServerCommand(nodes[0], context).Execute();

        Assert.Equal("B", pool.FindHost(match.Id));
        Assert.Equal("B", match.ServerId);
        Assert.Equal(MatchState.ConsentRequested, match.State);
        Assert.Throws<KeyNotFoundException>(() => feature.Snapshots.Get(match.Id));
    }

    [Fact]
    public void Mark_unavailable_migrates_matches_and_stops_future_allocations()
    {
        var feature = new GameplayFeature();
        var nodes = Nodes(Worker(), Worker());
        var pool = new ServerPool(nodes, new PreferFirstAvailable());
        var match = feature.StartMatch("existing", "p1", "p2");
        pool.TryAllocate(Slot(match.Id));
        var scheduler = new VirtualScheduler();
        var events = new RecordingServerEventBus();
        var context = Context(pool, new SnapshotServerMatchMigrator(feature.Context), scheduler, events);

        new MarkServerUnavailableCommand(nodes[0], context).Execute();

        Assert.Equal(ServerNodeState.Unavailable, pool.GetState("A"));
        Assert.Equal("B", pool.FindHost("existing"));
        Assert.Equal(0, feature.Snapshots.Get("existing").Tick);
        Assert.Equal("B", pool.TryAllocate(Slot("new")));
        Assert.IsType<ServerUnavailable>(Assert.Single(events.Published));
        Assert.Equal(0, scheduler.Pending);
        Assert.False(pool.MarkUnavailable("A", new RecordingMigrator()));
    }

    [Fact]
    public void Drain_timeout_marks_server_unavailable_after_configured_delay()
    {
        var cluster = Cluster();
        var context = Context(cluster.Pool, new RecordingMigrator(), cluster.Scheduler, cluster.Events);

        new BeginServerDrainCommand(cluster.Nodes[0], context).Execute();
        cluster.Scheduler.Advance(TimeSpan.FromSeconds(4));
        Assert.Equal(ServerNodeState.Draining, cluster.Pool.GetState("A"));
        cluster.Scheduler.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(ServerNodeState.Unavailable, cluster.Pool.GetState("A"));
        Assert.Equal(new IServerEvent[]
        {
            new ServerDrainRequested("A"),
            new ServerUnavailable("A")
        }, cluster.Events.Published);
        Assert.Equal(0, cluster.Scheduler.Pending);
    }

    [Fact]
    public void Immediate_stop_aborts_matches_and_clears_gameplay_timers_and_slots()
    {
        var feature = new GameplayFeature();
        var sourceWorker = Worker();
        var targetWorker = Worker();
        var nodes = Nodes(sourceWorker, targetWorker);
        var pool = new ServerPool(nodes, new PreferFirstAvailable());
        var match = feature.StartMatch("m1", "p1", "p2");
        pool.TryAllocate(Slot(match.Id));
        var context = Context(pool, new SnapshotServerMatchMigrator(feature.Context), new VirtualScheduler(),
            new RecordingServerEventBus());

        new StopServerImmediatelyCommand(nodes[0], context).Execute();
        new AbortMatchCommand(match, feature.Context).Execute();

        Assert.Equal(MatchState.Aborted, match.State);
        Assert.Equal(MatchState.Aborted, feature.Match.Store.GetStatus(match.Id).State);
        Assert.Equal(0, feature.Match.Scheduler.Pending);
        Assert.Null(pool.FindHost(match.Id));
        Assert.Empty(pool.GetMatches("A"));
        Assert.Equal(0, sourceWorker.SlotCount);
        Assert.Equal(ServerNodeState.Stopped, pool.GetState("A"));
        Assert.Throws<ArgumentNullException>(() => new AbortMatchCommand(null!, feature.Context));
        Assert.Throws<ArgumentNullException>(() => new AbortMatchCommand(match, null!));
    }

    [Fact]
    public void Stop_aborts_without_a_target_and_releases_the_source()
    {
        var nodes = new[] { new ServerNode("A", 1, Worker()), new ServerNode("B", 1, Worker()) };
        var pool = new ServerPool(nodes, new PreferFirstAvailable());
        var scheduler = new VirtualScheduler();
        var events = new RecordingServerEventBus();
        pool.TryAllocate(Slot("source"));
        pool.TryAllocate(Slot("target"));
        var context = Context(pool, new RecordingMigrator(), scheduler, events);
        pool.BeginDrain("B");

        new StopServerCommand(nodes[0], context).Execute();

        Assert.Equal(ServerNodeState.Stopped, pool.GetState("A"));
        Assert.Empty(pool.GetMatches("A"));
        Assert.Null(pool.FindHost("source"));
        Assert.Equal("B", pool.FindHost("target"));
    }

    [Fact]
    public void Repeated_lifecycle_commands_do_not_republish_events()
    {
        var cluster = Cluster();
        var context = Context(cluster.Pool, new RecordingMigrator(), cluster.Scheduler, cluster.Events);
        var node = cluster.Nodes[0];

        new StopServerCommand(node, context).Execute();
        new StopServerCommand(node, context).Execute();
        new MarkServerUnavailableCommand(node, context).Execute();
        new StopServerImmediatelyCommand(node, context).Execute();

        Assert.Single(cluster.Events.Published);
        Assert.IsType<ServerStopped>(cluster.Events.Published[0]);
    }

    [Fact]
    public void Lifecycle_context_validates_dependencies_timeout_and_node_arguments()
    {
        var pool = new ServerPool(Nodes(Worker(), Worker()));
        var migrator = new RecordingMigrator();
        var events = new RecordingServerEventBus();
        var scheduler = new VirtualScheduler();

        Assert.Throws<ArgumentNullException>(() =>
            new ServerLifecycleContext(null!, migrator, events, scheduler, TimeSpan.FromSeconds(1)));
        Assert.Throws<ArgumentNullException>(() =>
            new ServerLifecycleContext(pool, null!, events, scheduler, TimeSpan.FromSeconds(1)));
        Assert.Throws<ArgumentNullException>(() =>
            new ServerLifecycleContext(pool, migrator, null!, scheduler, TimeSpan.FromSeconds(1)));
        Assert.Throws<ArgumentNullException>(() =>
            new ServerLifecycleContext(pool, migrator, events, null!, TimeSpan.FromSeconds(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ServerLifecycleContext(pool, migrator, events, scheduler, TimeSpan.Zero));

        var context = Context(pool, migrator, scheduler, events);
        Assert.Throws<ArgumentNullException>(() => context.ScheduleUnavailable(null!));
        Assert.Throws<ArgumentNullException>(() => context.CancelUnavailable(null!));
        Assert.Throws<KeyNotFoundException>(() => pool.BeginDrain("missing"));
        Assert.Throws<KeyNotFoundException>(() => pool.GetState("missing"));
        Assert.Throws<KeyNotFoundException>(() => pool.GetMatches("missing"));
        Assert.Throws<ArgumentException>(() => pool.BeginDrain(" "));
    }

    [Fact]
    public void Commands_validate_dependencies_and_pool_rejects_invalid_migrators()
    {
        var node = new ServerNode("A", 1, Worker());
        var pool = new ServerPool([node]);
        var context = Context(pool, new RecordingMigrator(), new VirtualScheduler(), new RecordingServerEventBus());

        Assert.Throws<ArgumentNullException>(() => new BeginServerDrainCommand(null!, context));
        Assert.Throws<ArgumentNullException>(() => new BeginServerDrainCommand(node, null!));
        Assert.Throws<ArgumentNullException>(() => new StopServerCommand(null!, context));
        Assert.Throws<ArgumentNullException>(() => new StopServerCommand(node, null!));
        Assert.Throws<ArgumentNullException>(() => new MarkServerUnavailableCommand(null!, context));
        Assert.Throws<ArgumentNullException>(() => new MarkServerUnavailableCommand(node, null!));
        Assert.Throws<ArgumentNullException>(() => new StopServerImmediatelyCommand(null!, context));
        Assert.Throws<ArgumentNullException>(() => new StopServerImmediatelyCommand(node, null!));
        Assert.Throws<ArgumentNullException>(() => pool.Stop("A", null!));
        Assert.Throws<ArgumentNullException>(() => pool.MarkUnavailable("A", null!));
        Assert.Throws<ArgumentNullException>(() => pool.StopImmediately("A", null!));
    }

    [Fact]
    public void Allocation_rejects_a_strategy_that_selects_an_unregistered_server()
    {
        var pool = new ServerPool([new ServerNode("A", 1, Worker())], new FixedAllocationStrategy("missing"));

        Assert.Throws<InvalidOperationException>(() => pool.TryAllocate(Slot("m1")));
    }

    [Fact]
    public void Pool_migration_updates_the_match_directory_and_preserves_slots()
    {
        var cluster = Cluster();
        cluster.Pool.TryAllocate(Slot("m1"));
        var migrator = new RecordingMigrator();

        Assert.True(cluster.Pool.Stop("A", migrator));

        Assert.Equal(new[] { ("m1", "A", "B") }, migrator.Migrations);
        Assert.Equal("B", cluster.Pool.FindHost("m1"));
        Assert.Single(cluster.Pool.GetMatches("B"));
    }

    [Fact]
    public void Immediate_stop_invokes_the_migrator_for_each_active_match()
    {
        var cluster = Cluster();
        cluster.Pool.TryAllocate(Slot("m1"));
        var migrator = new RecordingMigrator();

        Assert.True(cluster.Pool.StopImmediately("A", migrator));

        Assert.Equal(new[] { "m1" }, migrator.Aborted);
        Assert.Null(cluster.Pool.FindHost("m1"));
    }

    [Fact]
    public void Runtime_stop_callback_is_used_when_server_pool_is_hosted()
    {
        var firstWorker = Worker();
        var secondWorker = Worker();
        using var server = new InProcessGameServer(
            [new ServerNode("A", 1, firstWorker), new ServerNode("B", 1, secondWorker)],
            new Mock<ICommandFactory>().Object,
            new Dictionary<string, Func<System.Text.Json.JsonElement, object[]>>());
        var migrator = new RecordingMigrator();

        Assert.True(server.Lifecycle.Stop("A", migrator));
        Assert.True(server.Lifecycle.StopImmediately("B", migrator));
        Assert.False(server.Lifecycle.Stop("A", migrator));
        Assert.False(server.Lifecycle.StopImmediately("B", migrator));
        Assert.Equal(ServerNodeState.Stopped, server.Lifecycle.GetState("A"));
        Assert.Equal(ServerNodeState.Stopped, server.Lifecycle.GetState("B"));
    }

    private static ClusterState Cluster()
    {
        var nodes = Nodes(Worker(), Worker());
        return new ClusterState(nodes, new ServerPool(nodes, new PreferFirstAvailable()),
            new VirtualScheduler(), new RecordingServerEventBus());
    }

    private static ServerNode[] Nodes(MatchWorker source, MatchWorker target) =>
    [
        new ServerNode("A", 4, source),
        new ServerNode("B", 4, target)
    ];

    private static MatchWorker Worker() => new([], Executor);

    private static MatchSlot Slot(string matchId) =>
        new(matchId, 8, TimeSpan.FromSeconds(1), TimeProvider.System, Executor);

    private static ServerLifecycleContext Context(
        IServerLifecycle lifecycle,
        IServerMatchMigrator migrator,
        IScheduler scheduler,
        IServerEventBus events) =>
        new(lifecycle, migrator, events, scheduler, TimeSpan.FromSeconds(5));

    private sealed record ClusterState(
        ServerNode[] Nodes,
        ServerPool Pool,
        VirtualScheduler Scheduler,
        RecordingServerEventBus Events);

    private sealed class PreferFirstAvailable : IServerAllocationStrategy
    {
        public string? Select(IEnumerable<ServerLoad> nodes) =>
            nodes.OrderBy(node => node.Id, StringComparer.Ordinal).FirstOrDefault(node => node.ActiveMatches < node.Capacity)?.Id;
    }

    private sealed class FixedAllocationStrategy(string serverId) : IServerAllocationStrategy
    {
        public string? Select(IEnumerable<ServerLoad> nodes) => serverId;
    }

    private sealed class RecordingMigrator : IServerMatchMigrator
    {
        public ICommandFactory Factory { get; } = new GameplayFeature().Context.Factory;

        public List<(string MatchId, string Source, string Target)> Migrations { get; } = new();

        public List<string> Aborted { get; } = new();

        public void Migrate(string matchId, string sourceNodeId, string targetNodeId) =>
            Migrations.Add((matchId, sourceNodeId, targetNodeId));

        public void Publish(IEvent domainEvent) { }

        public void Pause(string matchId) { }

        public void Resume(string matchId, string targetNodeId) { }

        public void Abort(string matchId, string reason) => Aborted.Add(matchId);
    }

    private sealed class RecordingServerEventBus : IServerEventBus
    {
        public List<IServerEvent> Published { get; } = new();

        public void Publish(IServerEvent serverEvent) => Published.Add(serverEvent);
    }

}
