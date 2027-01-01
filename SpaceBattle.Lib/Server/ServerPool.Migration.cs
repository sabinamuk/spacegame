namespace SpaceBattle.Lib.Server;

public sealed partial class ServerPool
{
    private readonly HashSet<string> _moving = new(StringComparer.Ordinal);

    public bool MigrateMatch(string matchId, string sourceNodeId, IServerMatchMigrator migrator)
    {
        ArgumentNullException.ThrowIfNull(migrator);
        lock (_lifecycleGate)
        {
            Placement placement;
            lock (_gate)
            {
                if (!Directory(matchId).TryGetValue(matchId, out placement!) ||
                    placement.NodeId != sourceNodeId || !_moving.Add(matchId))
                    return false;
            }

            // Never wait for an in-flight command while holding the routing lock.
            var transfer = new Transfer(this, placement, migrator);
            try
            {
                migrator.Factory.Create("Commands.BeginMigrationCommand", transfer).Execute();
                return transfer.Committed;
            }
            finally
            {
                lock (_gate)
                    _moving.Remove(matchId);
            }
        }
    }

    private sealed class Transfer(ServerPool pool, Placement source, IServerMatchMigrator migrator) : IMigrationContext
    {
        private Node? _target;
        private bool _detached;

        public string MatchId => source.MatchId;
        public string SourceId => source.NodeId;
        public string TargetId => _target!.Id;
        public IServerMatchMigrator Migrator => migrator;
        public bool Committed { get; private set; }

        public void Detach()
        {
            source.Worker.Detach(source.Slot);
            _detached = true;
        }

        public void ReserveTarget()
        {
            lock (pool._gate)
            {
                var candidates = pool._nodes.Values
                    .Where(node => node.Id != SourceId && node.State == ServerNodeState.Available &&
                                   node.ActiveMatches < node.Capacity)
                    .Select(node => new ServerLoad(node.Id, node.Capacity, node.ActiveMatches))
                    .ToArray();
                var id = pool._strategy.Select(candidates);
                if (!candidates.Any(node => node.Id == id))
                    throw new InvalidOperationException($"No available server can host match '{MatchId}'.");
                _target = pool._nodes[id!];
                _target.ActiveMatches++;
            }
        }

        public void Commit()
        {
            lock (pool._gate)
            {
                if (_target!.State != ServerNodeState.Available)
                    throw new InvalidOperationException($"Server '{TargetId}' is draining.");

                var worker = _target.Workers.MinBy(candidate => candidate.SlotCount)!;
                worker.AddSlot(source.Slot);
                pool.Directory(MatchId)[MatchId] = source with { NodeId = TargetId, Worker = worker };
                pool._nodes[SourceId].ActiveMatches--;
                pool._moving.Remove(MatchId);
                Committed = true;
            }
        }

        public void Release()
        {
            if (!_detached)
                Detach();

            lock (pool._gate)
            {
                pool.Directory(MatchId).Remove(MatchId);
                pool._nodes[SourceId].ActiveMatches--;
                if (_target != null)
                    _target.ActiveMatches--;
            }
        }
    }
}
