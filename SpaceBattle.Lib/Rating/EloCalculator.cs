namespace SpaceBattle.Lib.Rating;

public sealed class EloCalculator : IEloCalculator
{
    private const int K = 32;

    public IReadOnlyDictionary<string, int> Calculate(IMatchResult result)
    {
        var players = result.Players;
        if (players.Count is < 2 or > 8 || players.All(player => player.Place != 1) ||
            players.Any(player => player.Place != 1 + players.Count(other => other.Place < player.Place)))
            throw new ArgumentException("Expected 2–8 players ranked by place.", nameof(result));

        var deltas = players.ToDictionary(player => player.PlayerId, _ => 0, StringComparer.Ordinal);
        if (result.Outcome == MatchOutcome.Draw)
            return deltas;

        foreach (var player in players)
        {
            var opponents = players.Where(other => other.PlayerId != player.PlayerId).ToArray();
            var expected = opponents.Average(other =>
                1.0 / (1.0 + Math.Pow(10, ((double)other.Elo - player.Elo) / 400)));
            // Shared places split their points equally, independent of player id.
            var tied = opponents.Count(other => other.Place == player.Place);
            var score = (players.Count - player.Place - tied / 2.0) / opponents.Length;
            deltas[player.PlayerId] = (int)Math.Round(K * (score - expected));
        }

        deltas[result.Winners.Single()] -= deltas.Values.Sum();
        return deltas;
    }
}
