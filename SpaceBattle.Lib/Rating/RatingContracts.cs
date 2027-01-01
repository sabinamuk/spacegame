using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Lib.Rating;

public interface IProfile
{
    string PlayerId { get; }
    int Elo { get; }
}

public sealed record Profile(string PlayerId, int Elo) : IProfile;

public enum MatchOutcome
{
    Victory,
    Draw
}

public interface IMatchResult
{
    string MatchId { get; }
    MatchOutcome Outcome { get; }
    IReadOnlyList<string> Winners { get; }
    IReadOnlyList<PlayerStanding> Players { get; }
}

public sealed class MatchResult : IMatchResult
{
    public MatchResult(string matchId, IReadOnlyList<PlayerStanding> players)
    {
        MatchId = matchId;
        Players = Array.AsReadOnly(players.ToArray());
        var leaders = Players.Where(player => player.Place == 1).ToArray();
        Outcome = leaders.Length == 1 ? MatchOutcome.Victory : MatchOutcome.Draw;
        Winners = Outcome == MatchOutcome.Victory ? Array.AsReadOnly(new[] { leaders[0].PlayerId }) : [];
    }

    public string MatchId { get; }
    public MatchOutcome Outcome { get; }
    public IReadOnlyList<string> Winners { get; }
    public IReadOnlyList<PlayerStanding> Players { get; }
}

public sealed record ProfileCreated(string MatchId, IProfile Profile) : IEvent;
public sealed record MatchResultSaved(string MatchId) : IEvent;
public sealed record EloChanged(string MatchId, IProfile Profile, int Delta) : IEvent;

public interface ILeaderboard
{
    IReadOnlyList<LeaderboardEntry> Entries { get; }
}

public sealed record LeaderboardEntry(int Place, string PlayerId, int Elo);

public interface IEloCalculator
{
    IReadOnlyDictionary<string, int> Calculate(IMatchResult result);
}
