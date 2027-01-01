namespace SpaceBattle.Lib.Rating;

public interface IRatingStore
{
    bool TryCreate(IProfile profile);
    IProfile GetProfile(string playerId);
    bool TrySave(IMatchResult result);
    IMatchResult? FindResult(string matchId);
    IReadOnlyList<IMatchResult> History { get; }
    IReadOnlyList<EloChanged> Apply(IMatchResult result, IReadOnlyDictionary<string, int> deltas);
}

public sealed class InMemoryRatingStore : IRatingStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, IProfile> _profiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IMatchResult> _history = new(StringComparer.Ordinal);
    private readonly HashSet<string> _rated = new(StringComparer.Ordinal);

    public bool TryCreate(IProfile profile)
    {
        lock (_gate)
            return _profiles.TryAdd(profile.PlayerId, profile);
    }

    public IProfile GetProfile(string playerId)
    {
        lock (_gate)
            return _profiles[playerId];
    }

    public bool TrySave(IMatchResult result)
    {
        lock (_gate)
            return _history.TryAdd(result.MatchId, result);
    }

    public IMatchResult? FindResult(string matchId)
    {
        lock (_gate)
            return _history.GetValueOrDefault(matchId);
    }

    public IReadOnlyList<IMatchResult> History
    {
        get
        {
            lock (_gate)
                return _history.Values.ToArray();
        }
    }

    public IReadOnlyList<EloChanged> Apply(IMatchResult result, IReadOnlyDictionary<string, int> deltas)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_history.GetValueOrDefault(result.MatchId), result) ||
                result.Outcome == MatchOutcome.Draw || _rated.Contains(result.MatchId))
                return [];

            // Calculate against the match snapshot, but add to the latest profile.
            // Prepare every update before writing any to avoid partial batches.
            var changes = new List<EloChanged>();
            foreach (var player in result.Players)
            {
                var delta = deltas[player.PlayerId];
                if (delta == 0)
                    continue;

                var current = _profiles[player.PlayerId];
                var updated = new Profile(player.PlayerId, checked(current.Elo + delta));
                changes.Add(new EloChanged(result.MatchId, updated, delta));
            }

            foreach (var change in changes)
                _profiles[change.Profile.PlayerId] = change.Profile;
            _rated.Add(result.MatchId);
            return changes;
        }
    }
}
