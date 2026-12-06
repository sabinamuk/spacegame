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
    private bool _stopped;

    public InProcessGameServer(IEnumerable<ServerNode> nodes, ICommandFactory factory,
        IReadOnlyDictionary<string, Func<JsonElement, object[]>> bindings)
    {
        var topology = nodes.ToArray();
        _pool = new ServerPool(topology);
        var transport = new InProcessTransport(_pool);
        _endpoints = topology.ToDictionary(n => n.Id,
            n => new Endpoint(factory, new MessageRouter(n.Id, _pool, transport), bindings));
        _threads = topology.SelectMany(n => n.Workers.Select((w, i) => new WorkerThread(w, $"{n.Id}-{i}"))).ToArray();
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
