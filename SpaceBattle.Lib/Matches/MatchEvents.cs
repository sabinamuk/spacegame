namespace SpaceBattle.Lib.Matches;

public interface IEvent
{
    string MatchId { get; }
}

public sealed record MatchCreated(string MatchId, string[] Players) : IEvent;

public sealed record MatchConsentRequested(string MatchId) : IEvent;

public sealed record PlayerAcceptedMatch(string MatchId, string PlayerId) : IEvent;

public sealed record PlayersReady(string MatchId) : IEvent;

public sealed record ServerAllocated(string MatchId, string ServerId) : IEvent;

public sealed record MatchStarted(string MatchId) : IEvent;

public sealed record MatchSnapshotSaved(string MatchId, long Tick, DateTimeOffset CreatedAt) : IEvent;

public sealed record MatchCancelled(string MatchId, string Reason) : IEvent;

public sealed record ConsentTimedOut(string MatchId) : IEvent;

public interface ICancellationReason
{
    string Value { get; }
}

public sealed record CancellationReason(string Value) : ICancellationReason;
