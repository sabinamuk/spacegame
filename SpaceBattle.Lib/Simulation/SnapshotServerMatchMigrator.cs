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

    public void Migrate(string matchId, string sourceNodeId, string targetNodeId)
    {
        var match = _context.Matches.GetMatch(matchId);
        if (match.State != MatchState.Started)
        {
            match.ServerId = targetNodeId;
            _context.Events.Publish(new MatchServerChanged(matchId, targetNodeId));
            return;
        }

        new SaveMatchSnapshotCommand(match, _context).Execute();
        new RestoreMatchSnapshotCommand(match, _context).Execute();
        match.ServerId = targetNodeId;
        _context.Events.Publish(new MatchServerChanged(matchId, targetNodeId));
    }

    public void Abort(string matchId)
    {
        var match = _context.Matches.GetMatch(matchId);
        new AbortMatchCommand(match, _context).Execute();
    }
}
