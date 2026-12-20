using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Lib.Infrastructure;

public sealed class InMemoryMatchSnapshotStore : IMatchSnapshot
{
    private readonly object _sync = new();
    private readonly Dictionary<string, MatchSnapshotDto> _snapshots = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;

    public InMemoryMatchSnapshotStore(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
    }

    public MatchSnapshotDto Save(MatchStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(state.MatchId);

        var snapshot = new MatchSnapshotDto(state.MatchId, _timeProvider.GetUtcNow(), state.Copy());

        lock (_sync)
            _snapshots[state.MatchId] = snapshot;

        return snapshot.Copy();
    }

    public MatchSnapshotDto? LoadLatest(string matchId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(matchId);

        lock (_sync)
            return _snapshots.TryGetValue(matchId, out var snapshot) ? snapshot.Copy() : null;
    }
}
