using System.Collections.Concurrent;
using System.Threading.Channels;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Server;

namespace SpaceBattle.Lib.Runtime;

public sealed class MatchWorker
{
    private readonly ConcurrentDictionary<string, MatchSlot> _slots = new(StringComparer.Ordinal);
    private readonly MatchScheduler _scheduler = new();
    private readonly Channel<WorkerMessage> _inbox;
    private readonly CommandExecutor _executor;
    private readonly int _batchSize;
    private readonly object _iteration = new();
    private readonly object _writers = new();
    private WorkerMessage? _pending;

    public MatchWorker(
        IEnumerable<MatchSlot> slots,
        CommandExecutor executor,
        int inboxCapacity = 1024,
        int batchSize = 32)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inboxCapacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        _executor = executor ?? throw new ArgumentNullException(nameof(executor));
        _batchSize = batchSize;
        _inbox = Channel.CreateBounded<WorkerMessage>(new BoundedChannelOptions(inboxCapacity)
        {
            SingleReader = false,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });

        foreach (var slot in slots)
            AddSlot(slot);
    }

    public int SlotCount => _slots.Count;

    public void AddSlot(MatchSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (!_slots.TryAdd(slot.MatchId, slot))
            throw new InvalidOperationException($"Match '{slot.MatchId}' is already registered on this worker.");

        _scheduler.NotifyReady(slot);
    }

    internal void RemoveSlot(string matchId) => _slots.TryRemove(matchId, out _);

    public RoutingResult TryEnqueue(string matchId, ICommand command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(matchId);
        ArgumentNullException.ThrowIfNull(command);

        lock (_writers)
        {
            if (!_slots.TryGetValue(matchId, out var slot))
                return RoutingResult.MatchNotFound;

            return _inbox.Writer.TryWrite(new WorkerMessage(slot, command))
                ? RoutingResult.Accepted
                : RoutingResult.QueueFull;
        }
    }

    // The worker has one reader. Detach only between quanta, with writers fenced.
    internal void Detach(MatchSlot slot)
    {
        lock (_iteration)
            lock (_writers)
            {
                RemoveSlot(slot.MatchId);
                _scheduler.Remove(slot);
                if (_pending?.Slot == slot)
                {
                    slot.TransferPending(_pending.Command);
                    _pending = null;
                }

                for (var count = _inbox.Reader.Count; count > 0 && _inbox.Reader.TryRead(out var message); count--)
                {
                    if (message.Slot == slot)
                        slot.TransferPending(message.Command);
                    else
                        _inbox.Writer.TryWrite(message);
                }
            }
    }

    private bool RunQuantum()
    {
        lock (_iteration)
        {
            PumpInbox();
            return _scheduler.TryRunNext();
        }
    }

    public void RunIteration(TimeSpan idleDelay)
    {
        if (RunQuantum() || idleDelay == TimeSpan.Zero)
            return;

        using var timeout = new CancellationTokenSource(idleDelay);
        try
        {
            _inbox.Reader.WaitToReadAsync(timeout.Token).AsTask().GetAwaiter().GetResult();
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
    }

    public void Drain()
    {
        while (RunQuantum()) { }
    }

    private void PumpInbox()
    {
        for (var i = 0; i < _batchSize; i++)
        {
            if (_pending is null && !_inbox.Reader.TryRead(out _pending))
                return;

            var slot = _pending.Slot;
            var received = slot.Receive(_pending.Command);
            _scheduler.NotifyReady(slot);
            // Keep the oldest undelivered message until a quantum makes room.
            if (!received)
                return;
            _pending = null;
        }
    }

    private sealed record WorkerMessage(MatchSlot Slot, ICommand Command);
}
