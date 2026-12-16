using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Lib.Simulation;

public sealed record FieldPrepared(string MatchId) : IEvent;

public sealed record TerritoryCaptured(string MatchId, string TerritoryId, string PlayerId) : IEvent;

public sealed record TerritoryLost(string MatchId, string TerritoryId, string PreviousOwnerId) : IEvent;

public sealed record IncomeSourceOwnerChanged(string MatchId, string SourceId, string OwnerId) : IEvent;

public sealed record IncomeProduced(string MatchId, string SourceId, string OwnerId, int Amount) : IEvent;

public sealed record IncomeAccredited(string MatchId, string PlayerId, int Amount) : IEvent;

public sealed record MatchTimeExpired(string MatchId) : IEvent;

public static class GameplayTimerKeys
{
    public static string Income(string matchId) => "income:" + matchId;

    public static string MatchEnd(string matchId) => "match-end:" + matchId;
}
