using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Lib.Server;

public sealed record ServerNode(string Id, int CapacityPerWorker, params MatchWorker[] Workers) : IServerNode;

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

public sealed class ServerPool : IServerLifecycle
{
    private readonly object _gate = new();
    private readonly object _lifecycleGate = new();
    private readonly Dictionary<string, Node> _nodes = new(StringComparer.Ordinal);
    private readonly HashRing _ring;
    private readonly IServerAllocationStrategy _strategy;
    private readonly Dictionary<string, Action<bool>> _runtimeStops = new(StringComparer.Ordinal);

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

            var id = _strategy.Select(_nodes.Values
                .Where(n => n.State == ServerNodeState.Available)
                .Select(n => new ServerLoad(n.Id, n.Capacity, n.ActiveMatches)));
            if (id is null)
                return null;
            if (!_nodes.TryGetValue(id, out var node) || node.State != ServerNodeState.Available)
                throw new InvalidOperationException("Allocation strategy selected an unavailable node.");
            if (node.ActiveMatches >= node.Capacity)
                throw new InvalidOperationException("Allocation strategy selected a full node.");

            var worker = node.Workers.MinBy(w => w.SlotCount)!;
            worker.AddSlot(slot);
            directory.Add(slot.MatchId, new Placement(slot.MatchId, id, worker, slot));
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

    internal void RegisterRuntimeStop(string nodeId, Action<bool> stop)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        ArgumentNullException.ThrowIfNull(stop);
        lock (_gate)
            _runtimeStops.Add(nodeId, stop);
    }

    public bool BeginDrain(string serverId)
    {
        lock (_gate)
        {
            var node = GetNode(serverId);
            if (node.State != ServerNodeState.Available)
                return false;
            node.State = ServerNodeState.Draining;
            return true;
        }
    }

    public bool Stop(string serverId, IServerMatchMigrator migrator)
    {
        ArgumentNullException.ThrowIfNull(migrator);
        lock (_lifecycleGate)
        {
            Node node;
            lock (_gate)
            {
                node = GetNode(serverId);
                if (node.State == ServerNodeState.Stopped)
                    return false;
                if (node.State != ServerNodeState.Unavailable)
                    node.State = ServerNodeState.Draining;
            }
            StopRuntime(serverId, hard: false);
            lock (_gate)
            {
                node.State = ServerNodeState.Unavailable;
                MigrateMatches(node, migrator);
                node.State = ServerNodeState.Stopped;
            }
            return true;
        }
    }

    public bool MarkUnavailable(string serverId, IServerMatchMigrator migrator)
    {
        ArgumentNullException.ThrowIfNull(migrator);
        lock (_lifecycleGate)
        {
            Node node;
            lock (_gate)
            {
                node = GetNode(serverId);
                if (node.State == ServerNodeState.Stopped)
                    return false;
                if (node.State == ServerNodeState.Unavailable && PlacementsOn(node.Id).Length == 0)
                    return false;
                node.State = ServerNodeState.Unavailable;
            }
            StopRuntime(serverId, hard: true);
            lock (_gate)
                MigrateMatches(node, migrator);
            return true;
        }
    }

    public bool StopImmediately(string serverId, IServerMatchMigrator migrator)
    {
        ArgumentNullException.ThrowIfNull(migrator);
        lock (_lifecycleGate)
        {
            Node node;
            lock (_gate)
            {
                node = GetNode(serverId);
                if (node.State == ServerNodeState.Stopped)
                    return false;
                node.State = ServerNodeState.Unavailable;
            }
            StopRuntime(serverId, hard: true);
            lock (_gate)
            {
                foreach (var placement in PlacementsOn(node.Id).ToArray())
                {
                    migrator.Abort(placement.MatchId);
                    Release(placement.MatchId);
                }
                node.State = ServerNodeState.Stopped;
            }
            return true;
        }
    }

    public ServerNodeState GetState(string serverId)
    {
        lock (_gate)
            return GetNode(serverId).State;
    }

    public IReadOnlyList<string> GetMatches(string serverId)
    {
        lock (_gate)
        {
            GetNode(serverId);
            return PlacementsOn(serverId).Select(p => p.MatchId).Order(StringComparer.Ordinal).ToArray();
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
            if (placement?.NodeId != nodeId)
                return RoutingResult.MatchNotFound;
            return _nodes[nodeId].State != ServerNodeState.Available
                ? RoutingResult.MatchNotFound
                : placement.Worker.TryEnqueue(matchId, command);
        }
    }

    private void MigrateMatches(Node source, IServerMatchMigrator migrator)
    {
        foreach (var placement in PlacementsOn(source.Id).ToArray())
        {
            var targetId = _strategy.Select(_nodes.Values
                .Where(node => node.State == ServerNodeState.Available && node.ActiveMatches < node.Capacity)
                .Select(node => new ServerLoad(node.Id, node.Capacity, node.ActiveMatches)));
            if (targetId is null)
                throw new InvalidOperationException($"No available server can host match '{placement.MatchId}'.");

            var target = GetNode(targetId);
            migrator.Migrate(placement.MatchId, source.Id, target.Id);
            var worker = target.Workers.MinBy(candidate => candidate.SlotCount)!;
            worker.AddSlot(placement.Slot);
            placement.Worker.RemoveSlot(placement.MatchId);
            Directory(placement.MatchId)[placement.MatchId] = placement with { NodeId = target.Id, Worker = worker };
            source.ActiveMatches--;
            target.ActiveMatches++;
        }
    }

    private Placement[] PlacementsOn(string nodeId) =>
        _nodes.Values.SelectMany(node => node.Matches.Values)
            .Where(placement => placement.NodeId == nodeId)
            .ToArray();

    private Node GetNode(string serverId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serverId);
        return _nodes.TryGetValue(serverId, out var node)
            ? node
            : throw new KeyNotFoundException($"Server '{serverId}' is not registered.");
    }

    private void StopRuntime(string serverId, bool hard)
    {
        Action<bool>? stop;
        lock (_gate)
            _runtimeStops.TryGetValue(serverId, out stop);
        stop?.Invoke(hard);
    }

    private sealed record Placement(string MatchId, string NodeId, MatchWorker Worker, MatchSlot Slot);

    private sealed record Node(string Id, int Capacity, MatchWorker[] Workers)
    {
        public int ActiveMatches { get; set; }
        public ServerNodeState State { get; set; } = ServerNodeState.Available;
        public Dictionary<string, Placement> Matches { get; } = new(StringComparer.Ordinal);
    }
}
