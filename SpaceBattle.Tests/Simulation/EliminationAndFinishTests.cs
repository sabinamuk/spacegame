using SpaceBattle.Lib;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Simulation;

public class EliminationAndFinishTests
{
    [Fact]
    public void Losing_last_territory_eliminates_and_finishes()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var p1 = feature.Gameplay.GetAccount("m1", "p1");
        var p2 = feature.Gameplay.GetAccount("m1", "p2");
        feature.Gameplay.CreateShip("m1", "p1", 1, 0, 0, feature.Rules);
        var finished = new RecordingHandler();
        feature.Bus.Subscribe<MatchFinished>(finished);

        var territory = feature.Gameplay.GetTerritory("m1", "t-1-0");
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, territory, p1, feature.Context).Execute();

        Assert.True(p2.Eliminated);
        Assert.Equal(MatchState.Finished, match.State);
        Assert.Equal(0, feature.Match.Scheduler.Pending);
        Assert.Equal("p1", Assert.IsType<MatchFinished>(Assert.Single(finished.Events)).WinnerId);
        Assert.Equal("p1", feature.Gameplay.GetIncomeSource("m1", "s-1-0").OwnerId);
        Assert.Equal(MatchState.Finished, feature.Match.Store.GetStatus("m1").State);

        feature.Bus.Publish(new TerritoryLost("m1", "t-1-0", "p2"));
        Assert.Equal(MatchState.Finished, match.State);
    }

    [Fact]
    public void Owner_with_other_territory_is_not_eliminated_until_last_one_goes()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var p1 = feature.Gameplay.GetAccount("m1", "p1");
        var p2 = feature.Gameplay.GetAccount("m1", "p2");
        var p2Ship = feature.Gameplay.CreateShip("m1", "p2", 2, 0, 0, feature.Rules);
        var neutral = feature.Gameplay.GetTerritory("m1", "t-2-0");
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, neutral, p2, feature.Context).Execute();
        Assert.Equal("p2", neutral.OwnerId);
        feature.Gameplay.RemoveShip("m1", p2Ship.Id);
        feature.Gameplay.CreateShip("m1", "p1", 1, 0, 0, feature.Rules);
        feature.Gameplay.CreateShip("m1", "p1", 2, 0, 0, feature.Rules);

        var first = feature.Gameplay.GetTerritory("m1", "t-1-0");
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, first, p1, feature.Context).Execute();

        Assert.False(p2.Eliminated);
        Assert.Equal(MatchState.Started, match.State);

        var last = feature.Gameplay.GetTerritory("m1", "t-2-0");
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, last, p1, feature.Context).Execute();

        Assert.True(p2.Eliminated);
        Assert.Equal(MatchState.Finished, match.State);
    }

    [Fact]
    public void First_elimination_with_three_players_does_not_finish()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2", "p3");
        var p1 = feature.Gameplay.GetAccount("m1", "p1");
        var p2 = feature.Gameplay.GetAccount("m1", "p2");
        feature.Gameplay.CreateShip("m1", "p1", 1, 0, 0, feature.Rules);

        var first = feature.Gameplay.GetTerritory("m1", "t-1-0");
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, first, p1, feature.Context).Execute();

        Assert.True(p2.Eliminated);
        Assert.Equal(MatchState.Started, match.State);

        feature.Context.Factory.Create("Commands.EliminatePlayerCommand", match, p2, feature.Context).Execute();
        Assert.Equal(MatchState.Started, match.State);

        feature.Gameplay.CreateShip("m1", "p1", 2, 0, 0, feature.Rules);
        var second = feature.Gameplay.GetTerritory("m1", "t-2-0");
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, second, p1, feature.Context).Execute();

        Assert.Equal(MatchState.Finished, match.State);
    }

    [Fact]
    public void Eliminate_guards_are_enforced()
    {
        var feature = new GameplayFeature();
        var pending = feature.Match.CreateMatch("m1", "p1", "p2");
        var own = new Account("p1", new Money(300));

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.EliminatePlayerCommand", pending, own, feature.Context)
            .Execute());

        var feature2 = new GameplayFeature();
        var started = feature2.StartMatch("m1", "p1", "p2");
        var foreign = new Account("p1", new Money(300));

        Assert.Throws<InvalidOperationException>(() => feature2.Context.Factory
            .Create("Commands.EliminatePlayerCommand", started, foreign, feature2.Context)
            .Execute());
    }

    [Fact]
    public void Match_time_expiry_finishes_as_draw()
    {
        var rules = new GameRules
        {
            MatchDuration = TimeSpan.FromSeconds(2),
            TickInterval = TimeSpan.FromSeconds(1),
            IncomeInterval = TimeSpan.FromMinutes(1)
        };
        var feature = new GameplayFeature(rules);
        var match = feature.StartMatch("m1", "p1", "p2");
        var finished = new RecordingHandler();
        feature.Bus.Subscribe<MatchFinished>(finished);
        var p2 = feature.Gameplay.GetAccount("m1", "p2");

        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(MatchState.Finished, match.State);
        Assert.False(p2.Eliminated);
        Assert.Equal(string.Empty, Assert.IsType<MatchFinished>(Assert.Single(finished.Events)).WinnerId);
        Assert.Equal(0, feature.Match.Scheduler.Pending);
    }

    [Fact]
    public void Finish_before_start_does_nothing()
    {
        var feature = new GameplayFeature();
        var pending = feature.Match.CreateMatch("m1", "p1", "p2");

        feature.Context.Factory.Create("Commands.FinishMatchCommand", pending, feature.Context).Execute();

        Assert.Equal(MatchState.ConsentRequested, pending.State);
    }

    [Fact]
    public void Capture_requires_a_unique_present_owner_with_more_ships()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var p1 = feature.Gameplay.GetAccount("m1", "p1");
        var p2 = feature.Gameplay.GetAccount("m1", "p2");
        var neutral = feature.Gameplay.GetTerritory("m1", "t-2-0");

        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, neutral, p1, feature.Context).Execute();
        Assert.Equal(string.Empty, neutral.OwnerId);

        feature.Gameplay.CreateShip("m1", "p1", 2, 0, 0, feature.Rules);
        feature.Gameplay.CreateShip("m1", "p2", 2, 0, 0, feature.Rules);
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, neutral, p1, feature.Context).Execute();
        Assert.Equal(string.Empty, neutral.OwnerId);

        feature.Gameplay.CreateShip("m1", "p2", 2, 0, 0, feature.Rules);
        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, neutral, p1, feature.Context).Execute();
        Assert.Equal(string.Empty, neutral.OwnerId);

        feature.Context.Factory.Create("Commands.CaptureTerritoryCommand", match, neutral, p2, feature.Context).Execute();
        Assert.Equal("p2", neutral.OwnerId);
    }

    private sealed class RecordingHandler : IEventHandler
    {
        public List<IEvent> Events { get; } = new();

        public void Handle(IEvent domainEvent) => Events.Add(domainEvent);
    }
}
