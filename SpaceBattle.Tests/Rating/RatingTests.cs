using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Rating;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Tests.Runtime;
using SpaceBattle.Tests.Simulation;

namespace SpaceBattle.Tests.Rating;

public class RatingTests
{
    private readonly GameplayFeature _game = new();
    private readonly RatingContext _rating;
    private readonly Recorder _events = new();

    public RatingTests()
    {
        _rating = RatingModule.Attach(_game.Context);
        _game.Bus.Subscribe<ProfileCreated>(_events);
        _game.Bus.Subscribe<MatchFinished>(_events);
        _game.Bus.Subscribe<MatchResultSaved>(_events);
        _game.Bus.Subscribe<EloChanged>(_events);
    }

    [Fact]
    public void Time_limit_uses_territories_and_keeps_the_pre_match_ratings_in_history()
    {
        var match = _game.StartMatch("m", "p", "q");
        _game.Gameplay.GetTerritory("m", "t-2-0").OwnerId = "q";

        new ExpireMatchTimeCommand(match, _game.Context).Execute();

        var result = Assert.Single(_rating.Store.History);
        Assert.Equal("q", Assert.Single(_events.OfType<MatchFinished>()).WinnerId);
        Assert.Equal(MatchOutcome.Victory, result.Outcome);
        Assert.Equal("q", Assert.Single(result.Winners));
        Assert.Equal(new[] { new PlayerStanding("q", 2, 1, 1000), new PlayerStanding("p", 1, 2, 1000) }, result.Players);
        Assert.Equal(2, _events.OfType<ProfileCreated>().Count());
        Assert.Equal("m", Assert.Single(_events.OfType<MatchResultSaved>()).MatchId);
        Assert.Equal(new[] { 16, -16 }, _events.OfType<EloChanged>().Select(change => change.Delta));
        Assert.All(_events.OfType<EloChanged>(), change => Assert.Equal("m", change.MatchId));
        Assert.Equal(1016, _rating.Store.GetProfile("q").Elo);
        Assert.Equal(984, _rating.Store.GetProfile("p").Elo);
    }

    [Fact]
    public void Draw_is_kept_but_unequal_profiles_remain_unchanged()
    {
        var first = _game.StartMatch("first", "p", "q");
        _game.Gameplay.GetTerritory(first.Id, "t-2-0").OwnerId = "p";
        new FinishMatchCommand(first, _game.Context).Execute();
        var second = _game.StartMatch("second", "p", "q");

        new FinishMatchCommand(second, _game.Context).Execute();

        var draw = _rating.Store.FindResult("second")!;
        Assert.Equal(MatchOutcome.Draw, draw.Outcome);
        Assert.Empty(draw.Winners);
        Assert.Equal(new[] { 1016, 984 }, draw.Players.Select(p => p.Elo));
        Assert.Equal(2, _rating.Store.History.Count);
        Assert.Equal(2, _events.OfType<ProfileCreated>().Count());
        Assert.Equal(2, _events.OfType<EloChanged>().Count());
        Assert.Equal(1016, _rating.Store.GetProfile("p").Elo);
        Assert.Equal(984, _rating.Store.GetProfile("q").Elo);
    }

    [Fact]
    public void Replayed_events_do_not_duplicate_the_result_or_points()
    {
        var match = _game.StartMatch("m", "p", "q");
        _game.Gameplay.GetTerritory("m", "t-2-0").OwnerId = "p";
        new FinishMatchCommand(match, _game.Context).Execute();

        _game.Bus.Publish(new MatchFinished("m", "q"));
        _game.Bus.Publish(new MatchResultSaved("m"));

        Assert.Single(_rating.Store.History);
        Assert.Equal("p", Assert.Single(_rating.Store.FindResult("m")!.Winners));
        Assert.Equal(2, _events.OfType<EloChanged>().Count());
        Assert.Equal(1016, _rating.Store.GetProfile("p").Elo);
    }

    [Fact]
    public void Failed_migration_leaves_no_ranked_result_even_if_late_events_arrive()
    {
        var match = _game.StartMatch("m", "p", "q");
        _game.Gameplay.GetTerritory("m", "t-2-0").OwnerId = "p";
        var pool = Pool("m", withTarget: false);

        Assert.False(pool.MigrateMatch("m", "A", new SnapshotServerMatchMigrator(_game.Context)));
        new FinishMatchCommand(match, _game.Context).Execute();
        _game.Bus.Publish(new MatchFinished("m", "p"));
        _game.Bus.Publish(new MatchResultSaved("m"));
        var late = new MatchResult("m", MatchStandings.Calculate("m", _game.Gameplay));
        new SaveMatchResultCommand(late, _rating).Execute();
        new RecalculateEloCommand(late, _rating).Execute();

        Assert.Equal(MatchState.Aborted, match.State);
        Assert.Empty(_rating.Store.History);
        Assert.Empty(_events.OfType<EloChanged>());
        Assert.All(_rating.Leaderboard.Entries, row => Assert.Equal(1000, row.Elo));
    }

    [Fact]
    public void Migration_preserves_elimination_order_for_equal_territory_counts()
    {
        var match = _game.StartMatch("m", "p", "q", "r");
        var pool = Pool("m", withTarget: true);
        Capture(match, 1);
        Assert.Equal(MatchState.Started, match.State);

        Assert.True(pool.MigrateMatch("m", "A", new SnapshotServerMatchMigrator(_game.Context)));
        Capture(match, 2);

        Assert.Equal(MatchState.Finished, match.State);
        Assert.Equal(new[] { new PlayerStanding("p", 3, 1, 1000), new PlayerStanding("r", 0, 2, 1000),
            new PlayerStanding("q", 0, 3, 1000) }, Assert.Single(_rating.Store.History).Players);
        Assert.Equal(1000, _rating.Store.GetProfile("r").Elo);
        Assert.Equal(984, _rating.Store.GetProfile("q").Elo);
        Assert.Equal(2, _events.OfType<EloChanged>().Count());
    }

    [Fact]
    public void Two_overlapping_matches_apply_deltas_to_the_latest_profile()
    {
        var first = _game.StartMatch("a", "p", "q");
        var second = _game.StartMatch("b", "p", "r");

        Capture(first, 1);
        Capture(second, 1);

        Assert.Equal(1032, _rating.Store.GetProfile("p").Elo);
        Assert.All(_rating.Store.History, result => Assert.Equal(1000, result.Players[0].Elo));
    }

    [Fact]
    public void Restore_recovers_the_match_rating_and_elimination_order_from_the_snapshot()
    {
        var first = _game.StartMatch("a", "p", "q");
        Capture(first, 1);
        var second = _game.StartMatch("b", "q", "p", "r");
        Capture(second, 0);
        var account = _game.Gameplay.GetAccount("b", "q");
        new SaveMatchSnapshotCommand(second, _game.Context).Execute();

        account.Elo = 0;
        account.EliminationOrder = 0;
        new RestoreMatchSnapshotCommand(second, _game.Context).Execute();

        Assert.Equal(984, account.Elo);
        Assert.Equal(1, account.EliminationOrder);
    }

    [Fact]
    public void Concurrent_result_delivery_applies_the_batch_once()
    {
        var result = new MatchResult("m", [new("p", 2, 1, 1000), new("q", 1, 2, 1000)]);
        var store = _rating.Store;
        store.TryCreate(new Profile("p", 1000));
        store.TryCreate(new Profile("q", 1000));
        store.TrySave(result);
        var deltas = _rating.Calculator.Calculate(result);

        Parallel.For(0, 16, _ => store.Apply(result, deltas));

        Assert.Equal(1016, store.GetProfile("p").Elo);
        Assert.Equal(984, store.GetProfile("q").Elo);
    }

    [Fact]
    public void Incomplete_batch_does_not_apply_partial_updates()
    {
        var result = new MatchResult("m", [new("p", 2, 1, 1000), new("q", 1, 2, 1000)]);
        var store = _rating.Store;
        store.TryCreate(new Profile("p", 1000));
        store.TryCreate(new Profile("q", 1000));
        store.TrySave(result);

        Assert.Throws<KeyNotFoundException>(() => store.Apply(result, new Dictionary<string, int> { ["p"] = 16 }));
        Assert.Equal(1000, store.GetProfile("p").Elo);
        Assert.Equal(2, store.Apply(result, _rating.Calculator.Calculate(result)).Count);
    }

    private void Capture(IMatch match, int x)
    {
        _game.Gameplay.CreateShip(match.Id, "p", x, 0, 0, _game.Rules);
        var territory = _game.Gameplay.GetTerritory(match.Id, $"t-{x}-0");
        var owner = _game.Gameplay.GetAccount(match.Id, "p");
        new CaptureTerritoryCommand(match, territory, owner, _game.Context).Execute();
    }

    private static ServerPool Pool(string matchId, bool withTarget)
    {
        var executor = new CommandExecutor(new RecordingErrorHandler());
        var nodes = new List<ServerNode> { new("A", 1, new MatchWorker([], executor)) };
        if (withTarget)
            nodes.Add(new ServerNode("B", 1, new MatchWorker([], executor)));
        var pool = new ServerPool(nodes);
        pool.TryAllocate(new MatchSlot(matchId, 4, TimeSpan.FromSeconds(1), TimeProvider.System, executor));
        return pool;
    }

    private sealed class Recorder : List<IEvent>, IEventHandler
    {
        public void Handle(IEvent domainEvent) => Add(domainEvent);
    }
}
