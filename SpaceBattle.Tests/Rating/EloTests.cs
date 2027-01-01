using SpaceBattle.Lib.Rating;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Tests.Rating;

public class EloTests
{
    private readonly EloCalculator _calculator = new();

    [Theory]
    [InlineData(1000, 1000, 16)]
    [InlineData(1400, 1000, 3)]
    [InlineData(1000, 1400, 29)]
    public void Duel_uses_K_32_and_both_initial_ratings(int winner, int loser, int gain)
    {
        var deltas = _calculator.Calculate(Result(winner, loser));

        Assert.Equal(gain, deltas["p1"]);
        Assert.Equal(-gain, deltas["p2"]);
    }

    [Fact]
    public void Rounding_remainder_goes_to_the_winner()
    {
        var deltas = _calculator.Calculate(Result(1000, 1000, 1150));

        Assert.Equal(20, deltas["p1"]);
        Assert.Equal(3, deltas["p2"]);
        Assert.Equal(-23, deltas["p3"]);
    }

    [Fact]
    public void Shared_lower_place_splits_points_without_using_player_id_as_a_tiebreaker()
    {
        var result = new MatchResult("m", [new("p", 2, 1, 1000), new("b", 1, 2, 1000), new("a", 1, 2, 1000)]);

        var deltas = _calculator.Calculate(result);

        Assert.Equal(16, deltas["p"]);
        Assert.Equal(-8, deltas["a"]);
        Assert.Equal(-8, deltas["b"]);
    }

    [Fact]
    public void Tied_leaders_freeze_every_rating_even_for_lower_places()
    {
        var result = new MatchResult("m", [new("p", 2, 1, 2000), new("q", 2, 1, 900), new("r", 1, 3, 1300)]);

        Assert.All(_calculator.Calculate(result).Values, value => Assert.Equal(0, value));
        Assert.Equal(MatchOutcome.Draw, result.Outcome);
        Assert.Empty(result.Winners);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Every_supported_match_size_is_zero_sum(int count)
    {
        var result = Result(Enumerable.Range(0, count).Select(i => 900 + 75 * i).ToArray());

        var deltas = _calculator.Calculate(result);

        Assert.Equal(count, deltas.Count);
        Assert.Equal(0, deltas.Values.Sum());
        Assert.True(deltas["p1"] > 0);
        Assert.True(deltas[$"p{count}"] < 0);
    }

    [Fact]
    public void Invalid_count_places_and_duplicate_players_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => _calculator.Calculate(Result(1200)));
        Assert.Throws<ArgumentException>(() => _calculator.Calculate(Result(new int[9])));
        Assert.Throws<ArgumentException>(() => _calculator.Calculate(
            new MatchResult("m", [new("a", 2, 1, 900), new("b", 1, 3, 900)])));
        Assert.Throws<ArgumentException>(() => _calculator.Calculate(
            new MatchResult("m", [new("a", 2, 1, 900), new("a", 1, 2, 900)])));
    }

    private static MatchResult Result(params int[] ratings) =>
        new("m", ratings.Select((elo, i) => new PlayerStanding($"p{i + 1}", ratings.Length - i, i + 1, elo)).ToArray());
}
