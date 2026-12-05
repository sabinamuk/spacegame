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
            SingleReader = true,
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

    public RoutingResult TryEnqueue(string matchId, ICommand command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(matchId);
        ArgumentNullException.ThrowIfNull(command);

        if (!_slots.ContainsKey(matchId))
            return RoutingResult.MatchNotFound;

        return _inbox.Writer.TryWrite(new WorkerMessage(matchId, command))
            ? RoutingResult.Accepted
            : RoutingResult.QueueFull;
    }

    public void RunIteration(TimeSpan idleDelay)
    {
        var received = 0;

        while (received < _batchSize && _inbox.Reader.TryRead(out var message))
        {
            Deliver(message);
            received++;
        }

        if (_scheduler.TryRunNext())
            return;

        _inbox.Reader.WaitToReadAsync().AsTask().Wait(idleDelay);
    }

    public void Drain()
    {
        var idle = 0;

        while (idle < 2)
        {
            var delivered = false;

            while (_inbox.Reader.TryRead(out var message))
            {
                Deliver(message);
                delivered = true;
            }

            var executed = _scheduler.TryRunNext();

            if (!delivered && !executed)
                idle++;
            else
                idle = 0;
        }
    }

    private void Deliver(WorkerMessage message)
    {
        if (!_slots.TryGetValue(message.MatchId, out var slot))
            return;

        slot.Receive(message.Command);
        _scheduler.NotifyReady(slot);
    }

    private sealed record WorkerMessage(string MatchId, ICommand Command);
}
