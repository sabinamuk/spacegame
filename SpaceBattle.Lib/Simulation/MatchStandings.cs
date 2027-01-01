namespace SpaceBattle.Lib.Simulation;

public sealed record PlayerStanding(string PlayerId, int Territories, int Place, int Elo);

public static class MatchStandings
{
    public static IReadOnlyList<PlayerStanding> Calculate(string matchId, IGameplayStore gameplay)
    {
        var territories = gameplay.GetTerritories(matchId)
            .CountBy(territory => territory.OwnerId, StringComparer.Ordinal)
            .ToDictionary();
        var players = gameplay.GetAccounts(matchId)
            .Select(account => new
            {
                account.PlayerId,
                account.Elo,
                Territories = territories.GetValueOrDefault(account.PlayerId),
                SurvivedUntil = account.Eliminated ? account.EliminationOrder : int.MaxValue
            })
            .OrderByDescending(player => player.Territories)
            .ThenByDescending(player => player.SurvivedUntil)
            .ThenBy(player => player.PlayerId, StringComparer.Ordinal)
            .ToArray();

        var standings = new List<PlayerStanding>();
        var place = 1;
        for (var i = 0; i < players.Length; i++)
        {
            var player = players[i];
            if (i > 0 && (player.Territories != players[i - 1].Territories ||
                          player.SurvivedUntil != players[i - 1].SurvivedUntil))
                place = i + 1;
            standings.Add(new PlayerStanding(player.PlayerId, player.Territories, place, player.Elo));
        }
        return standings.AsReadOnly();
    }
}
