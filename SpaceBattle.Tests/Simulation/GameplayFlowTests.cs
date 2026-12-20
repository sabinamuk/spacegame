using SpaceBattle.Lib;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Simulation;

public class GameplayFlowTests
{
    [Fact]
    public void Start_prepares_field_accounts_and_timers()
    {
        var feature = new GameplayFeature();

        var match = feature.StartMatch("m1", "p1", "p2");

        Assert.Equal(MatchState.Started, match.State);
        Assert.Equal(4, feature.Match.Scheduler.Pending);

        var field = feature.Gameplay.GetField("m1");
        Assert.Equal(10, field.Width);
        Assert.Equal(10, field.Height);
        Assert.Equal(100, field.Territories.Length);
        Assert.Equal(2, field.IncomeSources.Length);
        Assert.Empty(field.Ships);
        Assert.Empty(field.Projectiles);

        var territory = feature.Gameplay.GetTerritory("m1", "t-0-0");
        Assert.Equal("p1", territory.OwnerId);
        Assert.Equal(0, territory.X);
        Assert.Equal(0, territory.Y);
        Assert.Equal("p2", feature.Gameplay.GetTerritory("m1", "t-1-0").OwnerId);
        Assert.Equal(string.Empty, feature.Gameplay.GetTerritory("m1", "t-2-0").OwnerId);

        var source = feature.Gameplay.GetIncomeSource("m1", "s-0-0");
        Assert.Equal("p1", source.OwnerId);
        Assert.Equal(0, source.X);
        Assert.Equal(0, source.Y);
        Assert.Equal(50, source.Amount);

        Assert.Equal(2, feature.Gameplay.GetAccounts("m1").Count);
        Assert.Equal(new Money(300), feature.Gameplay.GetAccount("m1", "p1").Balance);
    }

    [Fact]
    public void Income_is_accredited_every_30_seconds()
    {
        var feature = new GameplayFeature();
        feature.StartMatch("m1", "p1", "p2");

        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(new Money(350), feature.Gameplay.GetAccount("m1", "p1").Balance);
        Assert.Equal(new Money(350), feature.Gameplay.GetAccount("m1", "p2").Balance);

        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(new Money(400), feature.Gameplay.GetAccount("m1", "p1").Balance);
        Assert.Equal(4, feature.Match.Scheduler.Pending);
    }

    [Fact]
    public void Match_time_expires_after_10_minutes()
    {
        var feature = new GameplayFeature();
        feature.StartMatch("m1", "p1", "p2");
        var expired = 0;
        var handler = new CountingHandler(() => expired++);
        feature.Bus.Subscribe<MatchTimeExpired>(handler);

        for (var tick = 0; tick < 20; tick++)
            feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(30));

        Assert.Equal(1, expired);
        Assert.Equal(new Money(1250), feature.Gameplay.GetAccount("m1", "p1").Balance);
        Assert.Equal(MatchState.Finished, feature.Match.Store.GetMatch("m1").State);
        Assert.Equal(0, feature.Match.Scheduler.Pending);
    }

    [Fact]
    public void Capture_transfers_income_sources_to_new_owner()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var territory = feature.Gameplay.GetTerritory("m1", "t-0-0");
        var p2 = feature.Gameplay.GetAccount("m1", "p2");
        feature.Gameplay.CreateShip("m1", "p2", 0, 0, 0, feature.Rules);

        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, territory, p2, feature.Context).Execute();

        Assert.Equal("p2", territory.OwnerId);
        Assert.Equal("p2", feature.Gameplay.GetIncomeSource("m1", "s-0-0").OwnerId);
        Assert.Equal(MatchState.Finished, match.State);
    }

    [Fact]
    public void Capturing_neutral_territory_and_foreign_territory()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var p1 = feature.Gameplay.GetAccount("m1", "p1");
        var neutral = feature.Gameplay.GetTerritory("m1", "t-2-0");
        var foreign = feature.Gameplay.GetTerritory("m1", "t-1-0");
        feature.Gameplay.CreateShip("m1", "p1", 2, 0, 0, feature.Rules);
        feature.Gameplay.CreateShip("m1", "p1", 1, 0, 0, feature.Rules);

        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, neutral, p1, feature.Context).Execute();
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, neutral, p1, feature.Context).Execute();
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, foreign, p1, feature.Context).Execute();

        Assert.Equal("p1", neutral.OwnerId);
        Assert.Equal("p1", foreign.OwnerId);
        Assert.Equal("p1", feature.Gameplay.GetIncomeSource("m1", "s-1-0").OwnerId);
    }

    [Fact]
    public void Cancelled_match_cancels_gameplay_timers()
    {
        var feature = new GameplayFeature();
        feature.StartMatch("m1", "p1", "p2");
        Assert.Equal(4, feature.Match.Scheduler.Pending);

        feature.Bus.Publish(new MatchCancelled("m1", "aborted"));

        Assert.Equal(0, feature.Match.Scheduler.Pending);
    }

    [Fact]
    public void Cancel_during_consent_touches_missing_gameplay_timers_safely()
    {
        var feature = new GameplayFeature();
        var match = feature.Match.CreateMatch("m1", "p1", "p2");

        feature.Match.Commands.Create(
            "Commands.CancelMatchCommand",
            match,
            new CancellationReason("left"),
            feature.Match.Context).Execute();

        Assert.Equal(0, feature.Match.Scheduler.Pending);
    }

    private sealed class CountingHandler : IEventHandler
    {
        private readonly Action _action;

        public CountingHandler(Action action) => _action = action;

        public void Handle(IEvent domainEvent) => _action();
    }
}
