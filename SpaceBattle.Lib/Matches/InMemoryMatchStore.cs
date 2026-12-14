using SpaceBattle.Lib.CodeGeneration;

namespace SpaceBattle.Lib.Matches;

public sealed class InMemoryMatchStore : IMatchStore
{
    private readonly Dictionary<string, IMatch> _matches = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, IMatchPlayer>> _players = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IMatchStatusView> _statuses = new(StringComparer.Ordinal);
    private readonly AdapterGenerator _adapters = new();

    public InMemoryMatchStore()
    {
        MatchAdapters.RegisterPropertyStrategies();
    }

    public void Register(IMatch match)
    {
        ArgumentNullException.ThrowIfNull(match);

        if (_matches.ContainsKey(match.Id))
            throw new InvalidOperationException($"Match '{match.Id}' is already registered.");

        _matches.Add(match.Id, match);

        var players = new Dictionary<string, IMatchPlayer>(StringComparer.Ordinal);

        foreach (var playerId in match.Players)
        {
            var bag = new Dictionary<string, object>
            {
                [nameof(IMatchPlayer.PlayerId)] = playerId,
                [nameof(IMatchPlayer.Accepted)] = false
            };

            players.Add(playerId, _adapters.Create<IMatchPlayer>(bag));
        }

        _players.Add(match.Id, players);

        var statusBag = new Dictionary<string, object>
        {
            [nameof(IMatchStatusView.MatchId)] = match.Id,
            [nameof(IMatchStatusView.State)] = match.State,
            [nameof(IMatchStatusView.AcceptedCount)] = 0,
            [nameof(IMatchStatusView.ServerId)] = string.Empty,
            [nameof(IMatchStatusView.CancellationReason)] = string.Empty
        };

        _statuses.Add(match.Id, _adapters.Create<IMatchStatusView>(statusBag));
    }

    public IMatch GetMatch(string matchId) =>
        _matches.TryGetValue(matchId, out var match)
            ? match
            : throw new KeyNotFoundException($"Match '{matchId}' is not registered.");

    public IMatchPlayer GetPlayer(string matchId, string playerId) =>
        GetPlayers(matchId).FirstOrDefault(player => player.PlayerId == playerId)
        ?? throw new KeyNotFoundException($"Player '{playerId}' is not part of match '{matchId}'.");

    public IReadOnlyList<IMatchPlayer> GetPlayers(string matchId) =>
        _players.TryGetValue(matchId, out var players)
            ? players.Values.ToList()
            : throw new KeyNotFoundException($"Match '{matchId}' is not registered.");

    public bool ContainsPlayer(string matchId, string playerId) =>
        _players.TryGetValue(matchId, out var players) && players.ContainsKey(playerId);

    public IMatchStatusView GetStatus(string matchId) =>
        _statuses.TryGetValue(matchId, out var status)
            ? status
            : throw new KeyNotFoundException($"Match '{matchId}' is not registered.");
}
