namespace SpaceBattle.Lib.Runtime;

public sealed class MatchScheduler
{
    private readonly Queue<MatchSlot> _ready = new();
    private readonly HashSet<MatchSlot> _queued = new(ReferenceEqualityComparer.Instance);

    public bool HasWork
    {
        get { lock (_ready) return _ready.Count > 0; }
    }

    public void NotifyReady(MatchSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);

        lock (_ready)
        {
            if (slot.HasWork && _queued.Add(slot))
                _ready.Enqueue(slot);
        }
    }

    internal void Remove(MatchSlot slot)
    {
        lock (_ready)
        {
            _queued.Remove(slot);
            for (var count = _ready.Count; count > 0; count--)
            {
                var next = _ready.Dequeue();
                if (!ReferenceEquals(next, slot))
                    _ready.Enqueue(next);
            }
        }
    }

    public bool TryRunNext()
    {
        while (true)
        {
            MatchSlot? slot;
            lock (_ready)
            {
                if (!_ready.TryDequeue(out slot))
                    return false;
                _queued.Remove(slot);
            }

            if (!slot.HasWork)
                continue;

            slot.Execute();
            NotifyReady(slot);
            return true;
        }
    }
}
