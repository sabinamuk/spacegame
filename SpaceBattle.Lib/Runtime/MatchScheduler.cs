namespace SpaceBattle.Lib.Runtime;

public sealed class MatchScheduler
{
    private readonly Queue<MatchSlot> _ready = new();
    private readonly HashSet<MatchSlot> _queued = new(ReferenceEqualityComparer.Instance);

    public bool HasWork => _ready.Count > 0;

    public void NotifyReady(MatchSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (slot.HasWork && _queued.Add(slot))
            _ready.Enqueue(slot);
    }

    public bool TryRunNext()
    {
        while (_ready.TryDequeue(out var slot))
        {
            _queued.Remove(slot);

            if (!slot.HasWork)
                continue;

            slot.Execute();
            NotifyReady(slot);
            return true;
        }

        return false;
    }
}
