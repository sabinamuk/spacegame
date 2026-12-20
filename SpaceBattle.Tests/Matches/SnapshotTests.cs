using System.Text.Json;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Lib.Values;
using SpaceBattle.Tests.Simulation;

namespace SpaceBattle.Tests.Matches;

public class SnapshotTests
{
    [Fact]
    public void Match_state_dto_round_trips_all_fields_through_json()
    {
        var state = new MatchStateDto(
            "m1",
            12,
            TimeSpan.FromMinutes(4),
            10,
            10,
            4,
            8,
            new[] { new ShipStateDto("ship-3", "p1", 4, 5, 2, 80, 3, 1, false) },
            new[] { new ProjectileStateDto("projectile-7", "p2", 2, 3, -1, 0, 25, 7) },
            new[] { new TerritoryStateDto("t-0-0", 0, 0, "p1", new[] { "s-0-0" }) },
            new[] { new IncomeSourceStateDto("s-0-0", 0, 0, "p1", 50) },
            new Dictionary<string, int> { ["p1"] = 50, ["p2"] = 0 },
            new Dictionary<string, int> { ["p1"] = 450, ["p2"] = 250 },
            new[] { "p2" });

        var json = JsonSerializer.Serialize(state);
        var restored = JsonSerializer.Deserialize<MatchStateDto>(json);

        Assert.NotNull(restored);
        Assert.Equal(state.MatchId, restored.MatchId);
        Assert.Equal(state.Tick, restored.Tick);
        Assert.Equal(state.RemainingTime, restored.RemainingTime);
        Assert.Equal(state.FieldWidth, restored.FieldWidth);
        Assert.Equal(state.FieldHeight, restored.FieldHeight);
        Assert.Equal(state.NextShipId, restored.NextShipId);
        Assert.Equal(state.NextProjectileId, restored.NextProjectileId);
        Assert.Equal(state.Ships, restored.Ships);
        Assert.Equal(state.Projectiles, restored.Projectiles);
        Assert.Equal(state.Territories[0].Id, restored.Territories[0].Id);
        Assert.Equal(state.Territories[0].X, restored.Territories[0].X);
        Assert.Equal(state.Territories[0].Y, restored.Territories[0].Y);
        Assert.Equal(state.Territories[0].OwnerId, restored.Territories[0].OwnerId);
        Assert.Equal(state.Territories[0].IncomeSources, restored.Territories[0].IncomeSources);
        Assert.Equal(state.IncomeSources, restored.IncomeSources);
        Assert.Equal(state.Incomes.OrderBy(entry => entry.Key), restored.Incomes.OrderBy(entry => entry.Key));
        Assert.Equal(state.Balances.OrderBy(entry => entry.Key), restored.Balances.OrderBy(entry => entry.Key));
        Assert.Equal(state.EliminatedPlayers, restored.EliminatedPlayers);
    }

    [Fact]
    public void Save_snapshot_command_saves_a_detached_snapshot_and_publishes_event()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var ship = feature.Gameplay.CreateShip("m1", "p1", 4, 5, 2, feature.Rules);
        ship.Hp = 75;
        ship.Ammo = 2;
        ship.Cooldown = 1;
        var projectile = feature.Gameplay.CreateProjectile("m1", "p2", 2, 3, -1, 0, 25, 7);
        var account = feature.Gameplay.GetAccount("m1", "p1");
        account.Balance = new Money(450);
        var savedEvents = new SnapshotEvents();
        feature.Bus.Subscribe<MatchSnapshotSaved>(savedEvents);

        feature.Context.Factory.Create("Commands.SaveMatchSnapshotCommand", match, feature.Context).Execute();

        var snapshot = feature.Snapshots.LoadLatest("m1");
        Assert.NotNull(snapshot);
        Assert.Equal("m1", snapshot.MatchId);
        Assert.NotEqual(default, snapshot.CreatedAt);
        Assert.Equal(0L, snapshot.State.Tick);
        Assert.Equal(TimeSpan.FromMinutes(10), snapshot.State.RemainingTime);
        Assert.Equal(new ShipStateDto(ship.Id, "p1", 4, 5, 2, 75, 2, 1, false), snapshot.State.Ships[0]);
        Assert.Equal(new ProjectileStateDto(projectile.Id, "p2", 2, 3, -1, 0, 25, 7), snapshot.State.Projectiles[0]);
        Assert.Equal(100, snapshot.State.Territories.Length);
        Assert.Equal(2, snapshot.State.IncomeSources.Length);
        Assert.Equal(50, snapshot.State.Incomes["p1"]);
        Assert.Equal(450, snapshot.State.Balances["p1"]);
        Assert.Empty(snapshot.State.EliminatedPlayers);
        Assert.Single(savedEvents.Events);
        Assert.Equal(snapshot.State.Tick, savedEvents.Events[0].Tick);
        Assert.Equal(snapshot.CreatedAt, savedEvents.Events[0].CreatedAt);

        ship.X = 9;
        Assert.Equal(4, snapshot.State.Ships[0].X);
    }

    [Fact]
    public void Save_snapshot_command_rejects_an_unregistered_match()
    {
        var feature = new GameplayFeature();
        var match = MatchFactory.Create("missing", "p1", "p2");
        match.State = MatchState.Started;
        var command = feature.Context.Factory.Create(
            "Commands.SaveMatchSnapshotCommand",
            match,
            feature.Context);

        Assert.Throws<KeyNotFoundException>(() => command.Execute());
        Assert.Null(feature.Snapshots.LoadLatest("missing"));
    }

    [Fact]
    public void Save_snapshot_command_rejects_a_finished_match()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        feature.Context.Factory.Create("Commands.FinishMatchCommand", match, feature.Context).Execute();
        var command = feature.Context.Factory.Create("Commands.SaveMatchSnapshotCommand", match, feature.Context);

        Assert.Throws<InvalidOperationException>(() => command.Execute());
        Assert.Null(feature.Snapshots.LoadLatest("m1"));
    }

    [Fact]
    public void Tick_saves_snapshots_only_on_configured_tick_boundaries()
    {
        var feature = new GameplayFeature(new GameRules { MatchSnapshotIntervalTicks = 2 });
        feature.StartMatch("m1", "p1", "p2");
        var savedEvents = new SnapshotEvents();
        feature.Bus.Subscribe<MatchSnapshotSaved>(savedEvents);

        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        Assert.Empty(savedEvents.Events);
        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        Assert.Single(savedEvents.Events);
        Assert.Equal(2L, savedEvents.Events[0].Tick);
        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        Assert.Single(savedEvents.Events);
        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(2, savedEvents.Events.Count);
        Assert.Equal(4L, savedEvents.Events[1].Tick);
        var latest = feature.Snapshots.LoadLatest("m1");
        Assert.NotNull(latest);
        Assert.Equal(4L, latest.State.Tick);
    }

    [Fact]
    public void Tick_rejects_a_non_positive_snapshot_interval()
    {
        var feature = new GameplayFeature(new GameRules { MatchSnapshotIntervalTicks = 0 });
        var match = feature.StartMatch("m1", "p1", "p2");
        var command = feature.Context.Factory.Create("Commands.TickCommand", match, feature.Context);

        Assert.Throws<InvalidOperationException>(() => command.Execute());
        Assert.Equal(0L, feature.Gameplay.CaptureState("m1").Tick);
    }

    [Fact]
    public void Tick_does_not_schedule_more_work_or_save_after_match_finishes_mid_tick()
    {
        var feature = new GameplayFeature(new GameRules { MatchSnapshotIntervalTicks = 1 });
        var match = feature.StartMatch("m1", "p1", "p2");
        feature.Gameplay.CreateShip("m1", "p1", 5, 5, 1, feature.Rules);
        feature.Bus.Subscribe<ShipMoved>(new FinishOnShipMovedHandler(match, feature.Context));

        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(MatchState.Finished, match.State);
        Assert.Equal(1L, feature.Gameplay.CaptureState("m1").Tick);
        Assert.Equal(0, feature.Match.Scheduler.Pending);
        Assert.Null(feature.Snapshots.LoadLatest("m1"));
    }

    [Fact]
    public void Snapshot_save_failure_does_not_interrupt_tick_or_stop_future_ticks()
    {
        var feature = new GameplayFeature(
            new GameRules { MatchSnapshotIntervalTicks = 1 },
            new FailingSnapshotStore());
        feature.StartMatch("m1", "p1", "p2");

        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(1L, feature.Gameplay.CaptureState("m1").Tick);
        Assert.Equal(3, feature.Match.Scheduler.Pending);
        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(2L, feature.Gameplay.CaptureState("m1").Tick);
    }

    [Fact]
    public void Restore_snapshot_restores_gameplay_and_next_tick_continues_from_saved_state()
    {
        var feature = new GameplayFeature(new GameRules { MatchSnapshotIntervalTicks = 100 });
        var match = feature.StartMatch("m1", "p1", "p2");
        var ship = feature.Gameplay.CreateShip("m1", "p1", 0, 5, 1, feature.Rules);
        ship.Hp = 75;
        ship.Ammo = 2;
        ship.Cooldown = 2;
        var projectile = feature.Gameplay.CreateProjectile("m1", "p1", 2, 2, 1, 0, 17, 8);
        var territory = feature.Gameplay.GetTerritory("m1", "t-0-0");
        territory.OwnerId = "p2";
        feature.Gameplay.GetIncomeSource("m1", "s-0-0").OwnerId = "p2";
        feature.Gameplay.GetAccount("m1", "p1").Balance = new Money(425);
        feature.Gameplay.GetAccount("m1", "p2").Eliminated = true;
        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        feature.Context.Factory.Create("Commands.SaveMatchSnapshotCommand", match, feature.Context).Execute();
        var saved = feature.Snapshots.LoadLatest("m1");
        Assert.NotNull(saved);

        ship.X = 9;
        projectile.X = 9;
        territory.OwnerId = "p1";
        feature.Gameplay.GetIncomeSource("m1", "s-0-0").OwnerId = "p1";
        feature.Gameplay.GetAccount("m1", "p1").Balance = new Money(1);
        feature.Gameplay.GetAccount("m1", "p2").Eliminated = false;

        feature.Context.Factory.Create("Commands.RestoreMatchSnapshotCommand", match, feature.Context).Execute();

        var restoredShip = feature.Gameplay.GetShip("m1", ship.Id);
        var restoredProjectile = feature.Gameplay.GetProjectile("m1", projectile.Id);
        Assert.Equal(1L, feature.Gameplay.CaptureState("m1").Tick);
        Assert.Equal(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1), saved.State.RemainingTime);
        Assert.Equal(saved.State.RemainingTime, feature.Gameplay.CaptureState("m1").RemainingTime);
        Assert.Equal(3, feature.Match.Scheduler.Pending);
        Assert.Equal((1, 5, 75, 2, 1), (restoredShip.X, restoredShip.Y, restoredShip.Hp, restoredShip.Ammo, restoredShip.Cooldown));
        Assert.Equal((3, 2, 1, 0, 17, 7), (
            restoredProjectile.X,
            restoredProjectile.Y,
            restoredProjectile.Dx,
            restoredProjectile.Dy,
            restoredProjectile.Damage,
            restoredProjectile.Ttl));
        Assert.Equal("p2", feature.Gameplay.GetTerritory("m1", "t-0-0").OwnerId);
        Assert.Equal("p2", feature.Gameplay.GetIncomeSource("m1", "s-0-0").OwnerId);
        Assert.Equal(new Money(425), feature.Gameplay.GetAccount("m1", "p1").Balance);
        Assert.Equal(new Money(300), feature.Gameplay.GetAccount("m1", "p2").Balance);
        Assert.True(feature.Gameplay.GetAccount("m1", "p2").Eliminated);
        Assert.Equal(0, feature.Gameplay.CaptureState("m1").Incomes["p1"]);
        Assert.Equal(100, feature.Gameplay.CaptureState("m1").Incomes["p2"]);
        Assert.Equal("ship-2", feature.Gameplay.CreateShip("m1", "p1", 8, 8, 0, feature.Rules).Id);
        Assert.Equal(
            "projectile-2",
            feature.Gameplay.CreateProjectile("m1", "p1", 8, 8, 0, 0, 10, 5).Id);

        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(2L, feature.Gameplay.CaptureState("m1").Tick);
        Assert.Equal((2, 5), (restoredShip.X, restoredShip.Y));
        Assert.Equal((4, 2, 6), (restoredProjectile.X, restoredProjectile.Y, restoredProjectile.Ttl));
    }

    [Fact]
    public void Restore_snapshot_without_saved_state_throws()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var command = feature.Context.Factory.Create(
            "Commands.RestoreMatchSnapshotCommand",
            match,
            feature.Context);

        Assert.Throws<KeyNotFoundException>(() => command.Execute());
    }

    [Fact]
    public void Restore_snapshot_rejects_a_snapshot_with_invalid_identity()
    {
        var snapshots = new MutableSnapshotStore();
        var feature = new GameplayFeature(snapshots: snapshots);
        var match = feature.StartMatch("m1", "p1", "p2");
        var state = feature.Gameplay.CaptureState("m1");
        snapshots.Snapshot = new MatchSnapshotDto("other", DateTimeOffset.UtcNow, state);
        var command = feature.Context.Factory.Create("Commands.RestoreMatchSnapshotCommand", match, feature.Context);

        Assert.Throws<InvalidDataException>(() => command.Execute());
    }

    [Fact]
    public void Restore_snapshot_requires_the_registered_started_match_instance()
    {
        var feature = new GameplayFeature();
        var started = feature.StartMatch("m1", "p1", "p2");
        var otherInstance = MatchFactory.Create("m1", "p1", "p2");
        otherInstance.State = MatchState.Started;
        var unregisteredCommand = feature.Context.Factory.Create(
            "Commands.RestoreMatchSnapshotCommand",
            otherInstance,
            feature.Context);
        Assert.Throws<InvalidOperationException>(() => unregisteredCommand.Execute());

        var waiting = feature.Match.CreateMatch("waiting", "p1", "p2");
        var waitingCommand = feature.Context.Factory.Create(
            "Commands.RestoreMatchSnapshotCommand",
            waiting,
            feature.Context);
        Assert.Throws<InvalidOperationException>(() => waitingCommand.Execute());
        Assert.Equal(MatchState.Started, started.State);
    }

    [Fact]
    public void Gameplay_store_rejects_invalid_snapshot_state_and_missing_match()
    {
        var feature = new GameplayFeature();
        feature.StartMatch("m1", "p1", "p2");
        var state = feature.Gameplay.CaptureState("m1");

        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.CaptureState("missing"));
        Assert.Throws<ArgumentOutOfRangeException>(() => feature.Gameplay.AdvanceTick("m1", TimeSpan.Zero));
        Assert.Throws<InvalidDataException>(() => feature.Gameplay.RestoreState(state with { Tick = -1 }));
        Assert.Throws<InvalidDataException>(() => feature.Gameplay.RestoreState(
            state with { EliminatedPlayers = new[] { "missing" } }));
        Assert.Throws<InvalidDataException>(() => feature.Gameplay.RestoreState(
            state with { Incomes = new Dictionary<string, int>() }));
        var territories = state.Territories.ToArray();
        territories[0] = territories[0] with { OwnerId = "missing" };
        Assert.Throws<InvalidDataException>(() => feature.Gameplay.RestoreState(state with { Territories = territories }));
    }

    private sealed class MutableSnapshotStore : IMatchSnapshot
    {
        public MatchSnapshotDto? Snapshot { get; set; }

        public MatchSnapshotDto Save(MatchStateDto state)
        {
            var snapshot = new MatchSnapshotDto(state.MatchId, DateTimeOffset.UtcNow, state.Copy());
            Snapshot = snapshot;
            return snapshot;
        }

        public MatchSnapshotDto? LoadLatest(string matchId) => Snapshot?.Copy();
    }

    private sealed class FailingSnapshotStore : IMatchSnapshot
    {
        public MatchSnapshotDto Save(MatchStateDto state) => throw new IOException("snapshot failure");

        public MatchSnapshotDto? LoadLatest(string matchId) => null;
    }

    private sealed class SnapshotEvents : IEventHandler
    {
        public List<MatchSnapshotSaved> Events { get; } = new();

        public void Handle(IEvent domainEvent) => Events.Add((MatchSnapshotSaved)domainEvent);
    }

    private sealed class FinishOnShipMovedHandler : IEventHandler
    {
        private readonly IMatch _match;
        private readonly IGameplayContext _context;

        public FinishOnShipMovedHandler(IMatch match, IGameplayContext context)
        {
            _match = match;
            _context = context;
        }

        public void Handle(IEvent domainEvent) =>
            _context.Factory.Create("Commands.FinishMatchCommand", _match, _context).Execute();
    }
}
