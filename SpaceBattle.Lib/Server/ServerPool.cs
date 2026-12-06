using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Lib.Server;

public sealed record ServerNode(string Id, int CapacityPerWorker, params MatchWorker[] Workers);

public sealed record ServerLoad(string Id, int Capacity, int ActiveMatches);

public interface IServerAllocationStrategy
{
    string? Select(IEnumerable<ServerLoad> nodes);
}

public sealed class LeastLoadedAllocationStrategy : IServerAllocationStrategy
{
    public string? Select(IEnumerable<ServerLoad> nodes) => nodes
        .Where(node => node.ActiveMatches < node.Capacity)
        .OrderBy(node => node.ActiveMatches)
        .ThenBy(node => node.Id, StringComparer.Ordinal)
        .FirstOrDefault()?.Id;
}

public sealed class ServerPool
{
    private readonly object _gate = new();
    private readonly Dictionary<string, Node> _nodes = new(StringComparer.Ordinal);
    private readonly HashRing _ring;
    private readonly IServerAllocationStrategy _strategy;

    public ServerPool(IEnumerable<ServerNode> nodes, IServerAllocationStrategy? strategy = null)
    {
        _strategy = strategy ?? new LeastLoadedAllocationStrategy();
        var seen = new HashSet<MatchWorker>();
        foreach (var config in nodes)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(config.Id);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.CapacityPerWorker);
            if (config.Workers.Length == 0 || config.Workers.Any(w => w is null || w.SlotCount != 0 || !seen.Add(w)))
                throw new ArgumentException("Each node needs dedicated, initially empty workers.", nameof(nodes));

            var capacity = checked(config.CapacityPerWorker * config.Workers.Length);
            _nodes.Add(config.Id, new Node(config.Id, capacity, config.Workers.ToArray()));
        }
        _ring = new HashRing(_nodes.Keys);
    }

    // The ring owns the directory entry. The allocation strategy owns execution placement.
    private Dictionary<string, Placement> Directory(string matchId) => _nodes[_ring.Owner(matchId)].Matches;

    public string? TryAllocate(MatchSlot slot)
    {
        lock (_gate)
        {
            var directory = Directory(slot.MatchId);
            if (directory.TryGetValue(slot.MatchId, out var existing))
                return existing.NodeId;

            var id = _strategy.Select(_nodes.Values.Select(n => new ServerLoad(n.Id, n.Capacity, n.ActiveMatches)));
            if (id is null)
                return null;
            var node = _nodes[id];
            if (node.ActiveMatches >= node.Capacity)
                throw new InvalidOperationException("Allocation strategy selected a full node.");

            var worker = node.Workers.MinBy(w => w.SlotCount)!;
            worker.AddSlot(slot);
            directory.Add(slot.MatchId, new Placement(id, worker));
            node.ActiveMatches++;
            return id;
        }
    }

    public bool Release(string matchId)
    {
        lock (_gate)
        {
            if (!Directory(matchId).Remove(matchId, out var placement))
                return false;
            placement.Worker.RemoveSlot(matchId);
            _nodes[placement.NodeId].ActiveMatches--;
            return true;
        }
    }

    internal void ReleaseAll()
    {
        lock (_gate)
        {
            foreach (var node in _nodes.Values)
                foreach (var matchId in node.Matches.Keys.ToArray())
                    Release(matchId);
        }
    }

    public string? FindHost(string matchId)
    {
        lock (_gate)
            return Directory(matchId).GetValueOrDefault(matchId)?.NodeId;
    }

    internal RoutingResult DeliverLocal(string nodeId, string matchId, ICommand command)
    {
        lock (_gate)
        {
            var placement = Directory(matchId).GetValueOrDefault(matchId);
            return placement?.NodeId == nodeId
                ? placement.Worker.TryEnqueue(matchId, command)
                : RoutingResult.MatchNotFound;
        }
    }

    private sealed record Placement(string NodeId, MatchWorker Worker);

    private sealed record Node(string Id, int Capacity, MatchWorker[] Workers)
    {
        public int ActiveMatches { get; set; }
        public Dictionary<string, Placement> Matches { get; } = new(StringComparer.Ordinal);
    }
}
