using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Lib.Simulation;

public sealed record FieldPrepared(string MatchId) : IEvent;

public sealed record TerritoryCaptured(string MatchId, string TerritoryId, string PlayerId) : IEvent;

public sealed record TerritoryLost(string MatchId, string TerritoryId, string PreviousOwnerId) : IEvent;

public sealed record IncomeSourceOwnerChanged(string MatchId, string SourceId, string OwnerId) : IEvent;

public sealed record IncomeProduced(string MatchId, string SourceId, string OwnerId, int Amount) : IEvent;

public sealed record IncomeAccredited(string MatchId, string PlayerId, int Amount) : IEvent;

public sealed record MatchTimeExpired(string MatchId) : IEvent;

public sealed record FundsWithdrawn(string MatchId, string PlayerId, int Amount) : IEvent;

public sealed record PurchaseRejected(string MatchId, string PlayerId, string Reason) : IEvent;

public sealed record ShipSpawned(string MatchId, string ShipId, string OwnerId, int X, int Y, int Heading) : IEvent;

public sealed record ShipTurned(string MatchId, string ShipId, int Heading) : IEvent;

public sealed record ShipMoved(string MatchId, string ShipId, int X, int Y) : IEvent;

public sealed record ShipReachedBorder(string MatchId, string ShipId, int X, int Y) : IEvent;

public sealed record ShipsCollided(string MatchId, string FirstShipId, string SecondShipId) : IEvent;

public sealed record ShotFired(string MatchId, string ShipId, string ProjectileId, int Dx, int Dy) : IEvent;

public sealed record ShotRejected(string MatchId, string ShipId, string Reason) : IEvent;

public sealed record ProjectileMoved(string MatchId, string ProjectileId, int X, int Y) : IEvent;

public sealed record ProjectileHit(string MatchId, string ProjectileId, string ShipId) : IEvent;

public sealed record ProjectileExpired(string MatchId, string ProjectileId) : IEvent;

public sealed record DamageApplied(string MatchId, string ShipId, int Amount) : IEvent;

public sealed record ShipDestroyed(string MatchId, string ShipId, string OwnerId) : IEvent;

public sealed record PlayerEliminated(string MatchId, string PlayerId) : IEvent;

public sealed record MatchFinished(string MatchId, string WinnerId, IReadOnlyList<PlayerStanding>? Standings = null) : IEvent;

public sealed record MatchAborted(string MatchId, string Reason) : IEvent;

public static class GameplayTimerKeys
{
    internal static void CancelAll(IMatchTimer timer, string matchId)
    {
        timer.Cancel(Income(matchId));
        timer.Cancel(Tick(matchId));
        timer.Cancel(MatchEnd(matchId));
        timer.Cancel(Snapshot(matchId));
    }

    public static string Income(string matchId) => "income:" + matchId;

    public static string MatchEnd(string matchId) => "match-end:" + matchId;

    public static string Tick(string matchId) => "tick:" + matchId;

    public static string Snapshot(string matchId) => "snapshot:" + matchId;
}
