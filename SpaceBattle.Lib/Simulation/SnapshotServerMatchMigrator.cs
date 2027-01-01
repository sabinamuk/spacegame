using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Server;

namespace SpaceBattle.Lib.Simulation;

public sealed class SnapshotServerMatchMigrator : IServerMatchMigrator
{
    private readonly IGameplayContext _context;

    public SnapshotServerMatchMigrator(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public ICommandFactory Factory => _context.Factory;

    public void Publish(IEvent domainEvent) => _context.Events.Publish(domainEvent);

    public void Pause(string matchId)
    {
        var match = _context.Matches.GetMatch(matchId);
        if (match.State != MatchState.Started)
            return;

        _context.Factory.Create("Commands.SaveMatchSnapshotCommand", match, _context).Execute();
        GameplayTimerKeys.CancelAll(_context.Timer, matchId);
    }

    public void Migrate(string matchId, string sourceNodeId, string targetNodeId)
    {
        var match = _context.Matches.GetMatch(matchId);
        if (match.State == MatchState.Started)
            MatchSnapshotRestoration.RestoreState(match, _context);
    }

    public void Resume(string matchId, string targetNodeId)
    {
        var match = _context.Matches.GetMatch(matchId);
        if (match.State == MatchState.Started)
            MatchSnapshotRestoration.ResumeTimers(match, _context);

        match.ServerId = targetNodeId;
    }

    public void Abort(string matchId, string reason)
    {
        var match = _context.Matches.GetMatch(matchId);
        match.CancellationReason = reason;
        _context.Factory.Create("Commands.AbortMatchCommand", match, _context).Execute();
    }
}
