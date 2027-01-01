using Moq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Tests.Runtime;
using SpaceBattle.Tests.Simulation;

namespace SpaceBattle.Tests.Server;

public class MigrationTests
{
    private readonly GameplayFeature _game = new();
    private readonly CommandExecutor _executor = new(new RecordingErrorHandler());
    private readonly MatchWorker _source;
    private readonly MatchWorker _target;
    private readonly ServerPool _pool;
    private readonly SnapshotServerMatchMigrator _migrator;

    public MigrationTests()
    {
        _source = new MatchWorker([], _executor);
        _target = new MatchWorker([], _executor);
        _pool = new ServerPool([new ServerNode("A", 2, _source), new ServerNode("B", 1, _target)]);
        _migrator = new SnapshotServerMatchMigrator(_game.Context);
    }

    [Fact]
    public void Transfer_preserves_entities_time_and_scope_and_forwards_new_input()
    {
        var match = _game.StartMatch("m", "p1", "p2");
        var entries = new List<string>();
        var slot = new MatchSlot("m", 2, TimeSpan.FromSeconds(1), TimeProvider.System, _executor,
            command => new ActionCommand(() => { entries.Add("scope"); command.Execute(); }));
        Assert.Equal("A", _pool.TryAllocate(slot));
        _game.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        var remaining = _game.Match.Timer.GetRemainingTime(GameplayTimerKeys.MatchEnd("m"));
        var ship = _game.Gameplay.CreateShip("m", "p1", 1, 2, 3, _game.Rules);
        var projectile = _game.Gameplay.CreateProjectile("m", "p1", 1, 2, 0, 1, 3, 4);
        var account = _game.Gameplay.GetAccount("m", "p1");
        var router = new MessageRouter("A", _pool, new InProcessTransport(_pool));
        var queued = new ActionCommand(() => { ship.Hp--; entries.Add("before"); });
        Assert.Equal(RoutingResult.Accepted, router.Route("m", queued));
        var events = new List<IEvent>();
        var log = new Handler(events.Add);
        _game.Bus.Subscribe<MigrationStarted>(log);
        _game.Bus.Subscribe<MatchPaused>(log);
        _game.Bus.Subscribe<TargetServerAllocated>(log);
        _game.Bus.Subscribe<MatchRestored>(log);
        _game.Bus.Subscribe<MatchResumed>(log);
        _game.Bus.Subscribe<MigrationFinished>(log);
        _game.Bus.Subscribe<MatchPaused>(new Handler(_ =>
        {
            Assert.Equal(0, _game.Match.Scheduler.Pending);
            Assert.Equal(RoutingResult.QueueFull, router.Route("m", queued));
            Assert.False(_pool.MigrateMatch("m", "A", _migrator));
            Assert.False(_pool.Release("m"));
        }));

        Assert.True(_pool.MigrateMatch("m", "A", _migrator));

        Assert.Equal(new IEvent[] { new MigrationStarted("m", "A"), new MatchPaused("m"),
            new TargetServerAllocated("m", "B"), new MatchRestored("m", "B"),
            new MatchResumed("m", "B"), new MigrationFinished("m", "A", "B") }, events);
        Assert.Equal("B", _pool.FindHost("m"));
        Assert.Equal("B", match.ServerId);
        Assert.Equal(MatchState.Started, match.State);
        Assert.False(_pool.MigrateMatch("m", "A", _migrator));
        Assert.Same(ship, _game.Gameplay.GetShip("m", ship.Id));
        Assert.Same(projectile, _game.Gameplay.GetProjectile("m", projectile.Id));
        Assert.Same(account, _game.Gameplay.GetAccount("m", "p1"));
        Assert.Equal(remaining, _game.Match.Timer.GetRemainingTime(GameplayTimerKeys.MatchEnd("m")));
        Assert.Equal(4, _game.Match.Scheduler.Pending);
        Assert.Equal(RoutingResult.Forwarded, router.Route("m", new ActionCommand(() => entries.Add("after"))));
        _source.Drain();
        Assert.Empty(entries);
        _target.Drain();
        Assert.Equal(new[] { "scope", "before", "scope", "after" }, entries);
        Assert.Equal(_game.Rules.ShipHp - 1, ship.Hp);
        _game.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(2, _game.Gameplay.GetTick("m"));
    }

    [Fact]
    public void Ready_queue_pending_message_and_inbox_move_in_fifo_order_only_for_this_match()
    {
        _game.StartMatch("m", "p1", "p2");
        var order = new List<int>();
        var clock = new ManualTimeProvider();
        var slot = new MatchSlot("m", 2, TimeSpan.FromTicks(1), clock, _executor);
        _pool.TryAllocate(slot);
        _source.AddSlot(Slot("other"));
        ICommand Record(int number) => new ActionCommand(() =>
        {
            order.Add(number);
            clock.Advance(TimeSpan.FromTicks(1));
        });

        slot.Receive(Record(1));
        slot.Receive(Record(2));
        _source.TryEnqueue("m", Record(3));
        _source.TryEnqueue("other", Record(9));
        _source.TryEnqueue("m", Record(4));
        _source.RunIteration(TimeSpan.Zero);
        Assert.Equal(new[] { 1 }, order);

        var ready = Slot("ready");
        ready.Receive(Record(8));
        _source.AddSlot(ready);
        Assert.True(_pool.MigrateMatch("m", "A", _migrator));
        _source.Drain();
        Assert.Equal(new[] { 1, 8, 9 }, order);
        Assert.Equal(RoutingResult.MatchNotFound, _source.TryEnqueue("m", Record(6)));
        _target.TryEnqueue("m", Record(5));
        _target.Drain();
        Assert.Equal(new[] { 1, 8, 9, 2, 3, 4, 5 }, order);
    }

    [Fact]
    public void Worker_finishes_its_current_quantum_before_snapshot()
    {
        _game.StartMatch("m", "p1", "p2");
        var ship = _game.Gameplay.CreateShip("m", "p1", 1, 2, 3, _game.Rules);
        _pool.TryAllocate(Slot("m"));
        using var entered = new ManualResetEventSlim();
        using var moving = new ManualResetEventSlim();
        var deadline = TimeSpan.FromSeconds(5);
        _game.Bus.Subscribe<MigrationStarted>(new Handler(_ => moving.Set()));
        _source.TryEnqueue("m", new ActionCommand(() =>
        {
            entered.Set();
            if (moving.Wait(deadline))
                ship.Hp = 37;
        }));

        var worker = new WorkerThread(_source);
        worker.Start();
        try
        {
            Assert.True(entered.Wait(deadline));
            Assert.True(_pool.MigrateMatch("m", "A", _migrator));
            Assert.Equal(37, Assert.Single(_game.Snapshots.Get("m").Ships).Hp);
        }
        finally
        {
            moving.Set();
            worker.SoftStop();
            Assert.True(worker.Join(deadline));
        }
    }

    [Fact]
    public void Full_target_aborts_match_cancels_timers_and_releases_capacity()
    {
        var match = _game.StartMatch("m", "p1", "p2");
        _pool.TryAllocate(Slot("m"));
        _pool.TryAllocate(Slot("busy"));
        var events = new List<IEvent>();
        _game.Bus.Subscribe<MigrationFailed>(new Handler(events.Add));
        _game.Bus.Subscribe<MatchAborted>(new Handler(events.Add));

        Assert.False(_pool.MigrateMatch("m", "A", _migrator));

        var failure = Assert.IsType<MigrationFailed>(events[0]);
        Assert.Contains("No available server", failure.Reason);
        Assert.Equal(new MatchAborted("m", failure.Reason), events[1]);
        Assert.Equal(MatchState.Aborted, match.State);
        Assert.Equal(0, _game.Match.Scheduler.Pending);
        Assert.Null(_pool.FindHost("m"));
        Assert.Equal("B", _pool.FindHost("busy"));
        Assert.Equal(0, _source.SlotCount);
        Assert.Equal("A", _pool.TryAllocate(Slot("next")));
    }

    [Fact]
    public void Bad_snapshot_releases_reservation_so_the_next_match_can_move_during_drain()
    {
        var first = _game.StartMatch("a", "p1", "p2");
        var second = _game.StartMatch("b", "p3", "p4");
        var pool = new ServerPool([new ServerNode("A", 2, _source), new ServerNode("B", 1, _target)],
            new FirstAvailable());
        pool.TryAllocate(Slot("a"));
        pool.TryAllocate(Slot("b"));
        _game.Bus.Subscribe<TargetServerAllocated>(new Handler(e =>
        {
            if (e.MatchId == "a")
                _game.Snapshots.Save("a", _game.Snapshots.Get("a") with { Tick = -1 });
        }));

        Assert.True(pool.Stop("A", _migrator));

        Assert.Null(pool.FindHost("a"));
        Assert.Equal(MatchState.Aborted, first.State);
        Assert.Contains("tick", first.CancellationReason);
        Assert.Equal("B", pool.FindHost("b"));
        Assert.Equal(MatchState.Started, second.State);
        Assert.Equal(4, _game.Match.Scheduler.Pending);
        Assert.Equal(1, _target.SlotCount);
    }

    [Fact]
    public void Target_starting_drain_during_restore_cannot_take_ownership()
    {
        var match = _game.StartMatch("m", "p1", "p2");
        _pool.TryAllocate(Slot("m"));
        _game.Bus.Subscribe<MatchRestored>(new Handler(_ => _pool.BeginDrain("B")));

        Assert.False(_pool.MigrateMatch("m", "A", _migrator));

        Assert.Equal(MatchState.Aborted, match.State);
        Assert.Null(_pool.FindHost("m"));
        Assert.Equal(0, _target.SlotCount);
        Assert.Equal(0, _game.Match.Scheduler.Pending);
    }

    [Fact]
    public void Fault_before_pause_also_detaches_the_slot()
    {
        var match = _game.StartMatch("m", "p1", "p2");
        _pool.TryAllocate(Slot("m"));
        _game.Bus.Subscribe<MigrationStarted>(new Handler(_ => throw new InvalidOperationException("failure")));

        Assert.False(_pool.MigrateMatch("m", "A", _migrator));
        Assert.Equal(0, _source.SlotCount);
        Assert.Equal(MatchState.Aborted, match.State);
    }

    [Fact]
    public void Subscriber_error_after_commit_cannot_abort_a_running_slot()
    {
        var match = _game.StartMatch("m", "p1", "p2");
        _pool.TryAllocate(Slot("m"));
        _game.Bus.Subscribe<MatchResumed>(new Handler(_ => throw new InvalidOperationException("observer")));

        Assert.Throws<InvalidOperationException>(() => _pool.MigrateMatch("m", "A", _migrator));

        Assert.Equal(MatchState.Started, match.State);
        Assert.Equal("B", _pool.FindHost("m"));
        Assert.Equal(1, _target.SlotCount);
    }

    [Fact]
    public void Abort_before_start_also_cancels_the_consent_timeout()
    {
        var match = _game.Match.CreateMatch("waiting", "p1", "p2");

        new AbortMatchCommand(match, _game.Context).Execute();

        Assert.Equal(MatchState.Aborted, match.State);
        Assert.Equal("Server stopped immediately", match.CancellationReason);
        Assert.Equal(0, _game.Match.Scheduler.Pending);
    }

    [Fact]
    public void Generated_command_rejects_replay_of_the_same_request()
    {
        new CommandRegistrationGenerator().Register(typeof(BeginMigrationCommand).Assembly,
            type => type.Namespace == "SpaceBattle.Lib.Server");
        var context = new Mock<IMigrationContext>();
        context.SetupGet(c => c.Migrator).Returns(new Mock<IServerMatchMigrator>().Object);
        var command = _game.Match.Commands.Create("Commands.BeginMigrationCommand", context.Object);
        command.Execute();
        Assert.Throws<InvalidOperationException>(command.Execute);
        context.Verify(c => c.Commit(), Times.Once);
    }

    private MatchSlot Slot(string id) => new(id, 4, TimeSpan.FromSeconds(1), TimeProvider.System, _executor);

    private sealed class Handler(Action<IEvent> action) : IEventHandler
    {
        public void Handle(IEvent domainEvent) => action(domainEvent);
    }

    private sealed class FirstAvailable : IServerAllocationStrategy
    {
        public string? Select(IEnumerable<ServerLoad> nodes) => nodes.First().Id;
    }
}
