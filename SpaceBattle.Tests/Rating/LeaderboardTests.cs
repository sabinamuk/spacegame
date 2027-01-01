using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Rating;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Tests.Simulation;

namespace SpaceBattle.Tests.Rating;

public class LeaderboardTests
{
    [Fact]
    public void Read_model_orders_scores_and_shares_equal_places_without_changing_old_views()
    {
        var game = new GameplayFeature(new GameRules { StartingElo = 1200 });
        var rating = RatingModule.Attach(game.Context);
        Assert.Empty(rating.Leaderboard.Entries);
        var match = game.StartMatch("m", "z", "b", "a");
        var before = rating.Leaderboard.Entries;
        Assert.Equal(new[] { "a", "b", "z" }, before.Select(entry => entry.PlayerId));
        game.Gameplay.GetTerritory("m", "t-3-0").OwnerId = "z";

        new FinishMatchCommand(match, game.Context).Execute();

        Assert.Equal(new[] { new LeaderboardEntry(1, "z", 1216), new LeaderboardEntry(2, "a", 1192),
            new LeaderboardEntry(2, "b", 1192) }, rating.Leaderboard.Entries);
        Assert.All(before, entry =>
        {
            Assert.Equal(1200, entry.Elo);
            Assert.Equal(1, entry.Place);
        });
    }
}
