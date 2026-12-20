using Moq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Tests.Simulation;

public class MatchSnapshotGuardTests
{
    [Fact]
    public void Save_command_skips_a_match_that_has_not_started()
    {
        var feature = new GameplayFeature();
        var match = feature.Match.CreateMatch("m1", "p1", "p2");

        new SaveMatchSnapshotCommand(match, feature.Context).Execute();

        Assert.Throws<KeyNotFoundException>(() => feature.Snapshots.Get(match.Id));
    }

    [Fact]
    public void Restore_command_rejects_a_match_that_has_not_started()
    {
        var feature = new GameplayFeature();
        var match = feature.Match.CreateMatch("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(
            () => new RestoreMatchSnapshotCommand(match, feature.Context).Execute());
    }

    [Fact]
    public void Snapshot_commands_reject_a_nonpositive_interval()
    {
        var feature = new GameplayFeature(new GameRules { SnapshotInterval = TimeSpan.Zero });
        var match = feature.StartMatch("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(
            () => new SaveMatchSnapshotCommand(match, feature.Context).Execute());
        Assert.Throws<InvalidOperationException>(
            () => new RestoreMatchSnapshotCommand(match, feature.Context).Execute());
    }

    [Fact]
    public void Save_command_requires_a_state_store()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var context = CreateContext(new Mock<IGameplayStore>().Object);

        Assert.Throws<InvalidOperationException>(
            () => new SaveMatchSnapshotCommand(match, context).Execute());
    }

    [Fact]
    public void Save_command_requires_a_snapshot_context()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var context = CreateContext(new Mock<IMatchStateStore>().Object);

        Assert.Throws<InvalidOperationException>(
            () => new SaveMatchSnapshotCommand(match, context).Execute());
    }

    [Fact]
    public void Restore_command_requires_a_state_store()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var context = new GameplayContext(
            new Mock<IGameplayStore>().Object,
            feature.Match.Store,
            feature.Match.Timer,
            feature.Match.Bus,
            feature.Match.Commands,
            feature.Rules);

        Assert.Throws<InvalidOperationException>(
            () => new RestoreMatchSnapshotCommand(match, context).Execute());
    }

    [Fact]
    public void Restore_command_requires_a_snapshot_context()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var context = CreateContext(new Mock<IMatchStateStore>().Object);

        Assert.Throws<InvalidOperationException>(
            () => new RestoreMatchSnapshotCommand(match, context).Execute());
    }

    [Fact]
    public void Restore_command_reuses_an_already_prepared_store()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        new SaveMatchSnapshotCommand(match, feature.Context).Execute();

        new RestoreMatchSnapshotCommand(match, feature.Context).Execute();

        Assert.Equal(0, feature.Gameplay.GetTick(match.Id));
    }

    [Fact]
    public void Tick_command_requires_a_state_store()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var context = CreateContext(new Mock<IGameplayStore>().Object);

        Assert.Throws<InvalidOperationException>(() => new TickCommand(match, context).Execute());
    }

    [Fact]
    public void Gameplay_store_rejects_negative_tick_and_remaining_time()
    {
        var feature = new GameplayFeature();
        feature.StartMatch("m1", "p1", "p2");
        var empty = Array.Empty<ShipStateDto>();
        var noProjectiles = Array.Empty<ProjectileStateDto>();
        var noTerritories = Array.Empty<TerritoryStateDto>();
        var noIncomeSources = Array.Empty<IncomeSourceStateDto>();
        var noBalances = Array.Empty<AccountStateDto>();

        Assert.Throws<ArgumentOutOfRangeException>(() => feature.Gameplay.Restore(
            "m1",
            new MatchStateDto(-1, empty, noProjectiles, noTerritories, noIncomeSources, noBalances, TimeSpan.Zero)));
        Assert.Throws<ArgumentOutOfRangeException>(() => feature.Gameplay.Restore(
            "m1",
            new MatchStateDto(0, empty, noProjectiles, noTerritories, noIncomeSources, noBalances, TimeSpan.FromTicks(-1))));
    }

    [Fact]
    public void Gameplay_store_rejects_snapshot_entities_from_another_match()
    {
        var feature = new GameplayFeature();
        feature.StartMatch("m1", "p1", "p2");

        var state = new MatchStateDto(
            0,
            Array.Empty<ShipStateDto>(),
            Array.Empty<ProjectileStateDto>(),
            Array.Empty<TerritoryStateDto>(),
            Array.Empty<IncomeSourceStateDto>(),
            Array.Empty<AccountStateDto>(),
            TimeSpan.FromMinutes(1));

        Assert.Throws<InvalidOperationException>(() => feature.Gameplay.Restore("m1", state));
    }

    [Fact]
    public void Match_timer_throws_when_remaining_time_is_unavailable()
    {
        var timer = new MatchTimer(new VirtualScheduler());
        Assert.Throws<KeyNotFoundException>(() => timer.GetRemainingTime("missing"));

        var scheduler = new Mock<IScheduler>();
        var unsupportedTimer = new MatchTimer(scheduler.Object);
        unsupportedTimer.Schedule("m1", TimeSpan.FromSeconds(1), new EmptyCommand());

        Assert.Throws<NotSupportedException>(() => unsupportedTimer.GetRemainingTime("m1"));
    }

    [Fact]
    public void Default_match_timer_remaining_time_is_not_supported()
    {
        IMatchTimer timer = new BasicMatchTimer();

        Assert.Throws<NotSupportedException>(() => timer.GetRemainingTime("m1"));
    }

    private static IGameplayContext CreateContext(IGameplayStore gameplay)
    {
        var context = new Mock<IGameplayContext>();
        context.SetupGet(item => item.Gameplay).Returns(gameplay);
        context.SetupGet(item => item.Rules).Returns(GameRules.Default);
        return context.Object;
    }

    private sealed class BasicMatchTimer : IMatchTimer
    {
        public void Schedule(string matchId, TimeSpan delay, ICommand command)
        {
        }

        public void Cancel(string matchId)
        {
        }
    }
}
