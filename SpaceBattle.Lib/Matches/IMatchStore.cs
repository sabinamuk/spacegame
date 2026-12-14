namespace SpaceBattle.Lib.Matches;

public interface IMatchStore
{
    void Register(IMatch match);

    IMatch GetMatch(string matchId);

    IMatchPlayer GetPlayer(string matchId, string playerId);

    IReadOnlyList<IMatchPlayer> GetPlayers(string matchId);

    bool ContainsPlayer(string matchId, string playerId);

    IMatchStatusView GetStatus(string matchId);
}
