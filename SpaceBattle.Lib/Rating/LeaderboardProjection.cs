using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Lib.Rating;

public sealed class LeaderboardProjection(IRatingStore store) : ILeaderboard, IEventHandler
{
    private readonly Dictionary<string, int> _scores = new(StringComparer.Ordinal);
    private IReadOnlyList<LeaderboardEntry> _entries = [];

    public IReadOnlyList<LeaderboardEntry> Entries
    {
        get { lock (_scores) return _entries; }
    }

    public void Handle(IEvent domainEvent)
    {
        var id = domainEvent is ProfileCreated created
            ? created.Profile.PlayerId
            : ((EloChanged)domainEvent).Profile.PlayerId;

        lock (_scores)
        {
            // A delayed notification must not overwrite a newer profile.
            _scores[id] = store.GetProfile(id).Elo;
            var entries = new List<LeaderboardEntry>();
            var place = 0;
            foreach (var (playerId, elo) in _scores.OrderByDescending(pair => pair.Value)
                         .ThenBy(pair => pair.Key, StringComparer.Ordinal))
            {
                if (entries.Count == 0 || entries[^1].Elo != elo)
                    place = entries.Count + 1;
                entries.Add(new LeaderboardEntry(place, playerId, elo));
            }

            _entries = entries.AsReadOnly();
        }
    }
}
