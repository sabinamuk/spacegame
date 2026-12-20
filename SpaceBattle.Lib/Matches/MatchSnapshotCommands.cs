using System.Diagnostics;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Lib.Matches;

public sealed class SaveMatchSnapshotCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public SaveMatchSnapshotCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        EnsureStartedMatch();
        var state = _context.Gameplay.CaptureState(_match.Id);

        MatchSnapshotDto snapshot;
        try
        {
            snapshot = _context.Snapshots.Save(state);
        }
        catch (Exception exception)
        {
            Trace.TraceError(
                "Failed to save snapshot for match '{0}' at tick {1}: {2}",
                _match.Id,
                state.Tick,
                exception);
            return;
        }

        _context.Events.Publish(new MatchSnapshotSaved(_match.Id, snapshot.State.Tick, snapshot.CreatedAt));
    }

    private void EnsureStartedMatch()
    {
        if (!ReferenceEquals(_context.Matches.GetMatch(_match.Id), _match))
            throw new InvalidOperationException($"Match '{_match.Id}' is not registered in this context.");

        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Cannot save snapshot for match '{_match.Id}' in state {_match.State}.");
    }
}

public sealed class RestoreMatchSnapshotCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public RestoreMatchSnapshotCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (!ReferenceEquals(_context.Matches.GetMatch(_match.Id), _match))
            throw new InvalidOperationException($"Match '{_match.Id}' is not registered in this context.");

        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Cannot restore snapshot for match '{_match.Id}' in state {_match.State}.");

        var snapshot = _context.Snapshots.LoadLatest(_match.Id)
            ?? throw new KeyNotFoundException($"No snapshot exists for match '{_match.Id}'.");

        if (!string.Equals(snapshot.MatchId, _match.Id, StringComparison.Ordinal) ||
            !string.Equals(snapshot.State.MatchId, _match.Id, StringComparison.Ordinal) ||
            !_match.Players.ToHashSet(StringComparer.Ordinal).SetEquals(snapshot.State.Balances.Keys))
        {
            throw new InvalidDataException($"Snapshot identity or players do not match match '{_match.Id}'.");
        }

        _context.Gameplay.RestoreState(snapshot.State);
        RestartTimers(snapshot.State.RemainingTime);
    }

    private void RestartTimers(TimeSpan remainingTime)
    {
        _context.Timer.Cancel(GameplayTimerKeys.Tick(_match.Id));
        _context.Timer.Cancel(GameplayTimerKeys.Income(_match.Id));
        _context.Timer.Cancel(GameplayTimerKeys.MatchEnd(_match.Id));

        var tick = _context.Factory.Create("Commands.TickCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Tick(_match.Id), _context.Rules.TickInterval, tick);

        var income = _context.Factory.Create("Commands.ProduceIncomeCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Income(_match.Id), _context.Rules.IncomeInterval, income);

        var expire = _context.Factory.Create("Commands.ExpireMatchTimeCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.MatchEnd(_match.Id), remainingTime, expire);
    }
}
