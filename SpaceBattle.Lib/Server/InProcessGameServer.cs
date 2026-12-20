using System.Text.Json;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Lib.Server;

public sealed class InProcessGameServer : IDisposable
{
    private readonly object _gate = new();
    private readonly ServerPool _pool;
    private readonly Dictionary<string, Endpoint> _endpoints;
    private readonly WorkerThread[] _threads;
    private readonly Dictionary<string, WorkerThread[]> _threadsByNode;
    private bool _stopped;

    public IServerLifecycle Lifecycle => _pool;

    public InProcessGameServer(IEnumerable<ServerNode> nodes, ICommandFactory factory,
        IReadOnlyDictionary<string, Func<JsonElement, object[]>> bindings)
    {
        var topology = nodes.ToArray();
        _pool = new ServerPool(topology);
        var transport = new InProcessTransport(_pool);
        _endpoints = topology.ToDictionary(n => n.Id,
            n => new Endpoint(factory, new MessageRouter(n.Id, _pool, transport), bindings));
        _threadsByNode = topology.ToDictionary(
            n => n.Id,
            n => n.Workers.Select((worker, i) => new WorkerThread(worker, $"{n.Id}-{i}")).ToArray(),
            StringComparer.Ordinal);
        _threads = _threadsByNode.Values.SelectMany(threads => threads).ToArray();
        foreach (var (nodeId, threads) in _threadsByNode)
            _pool.RegisterRuntimeStop(nodeId, hard =>
            {
                foreach (var thread in threads)
                {
                    if (hard)
                        thread.HardStop();
                    else
                        thread.SoftStop();
                }
                foreach (var thread in threads)
                    thread.Join(Timeout.InfiniteTimeSpan);
            });
        foreach (var thread in _threads)
            thread.Start();
    }

    public string? OpenMatch(MatchSlot slot)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopped, this);
            return _pool.TryAllocate(slot);
        }
    }

    public RoutingResult Receive(string ingressNode, string json)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopped, this);
            return _endpoints[ingressNode].Receive(json);
        }
    }

    public bool CloseMatch(string matchId)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopped, this);
            return _pool.Release(matchId);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_stopped)
                return;
            _stopped = true;
            foreach (var thread in _threads)
                thread.SoftStop();
        }
        foreach (var thread in _threads)
            thread.Join(Timeout.InfiniteTimeSpan);
        _pool.ReleaseAll();
    }
}
