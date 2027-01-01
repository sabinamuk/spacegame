using SpaceBattle.Lib.Commands;

namespace SpaceBattle.Lib.Runtime;

public sealed class MatchSlot
{
    private readonly CommandQueue _queue;
    // The old worker already accepted this tail. It precedes any new arrivals.
    private readonly Queue<ICommand> _transferred = new();
    private readonly TimeSpan _quantum;
    private readonly TimeProvider _clock;
    private readonly CommandExecutor _executor;
    private readonly ICommand _scopedQuantum;

    public MatchSlot(
        string matchId,
        int capacity,
        TimeSpan quantum,
        TimeProvider clock,
        CommandExecutor executor,
        Func<ICommand, ICommand>? scope = null)
    {
        if (string.IsNullOrWhiteSpace(matchId))
            throw new ArgumentException("Match identifier cannot be empty.", nameof(matchId));

        if (quantum <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(quantum), "Quantum must be positive.");

        MatchId = matchId;
        _queue = new CommandQueue(capacity);
        _quantum = quantum;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _executor = executor ?? throw new ArgumentNullException(nameof(executor));

        var wrap = scope ?? (command => command);
        _scopedQuantum = wrap(new QuantumCommand(this));
    }

    public string MatchId { get; }

    public bool HasWork => !_queue.IsEmpty || _transferred.Count != 0;

    public bool Receive(ICommand command) => _transferred.Count == 0 && _queue.TryEnqueue(command);

    internal void TransferPending(ICommand command) => _transferred.Enqueue(command);

    public void Execute()
    {
        if (HasWork)
            _scopedQuantum.Execute();
    }

    private void ExecuteQuantum()
    {
        var startedAt = _clock.GetTimestamp();

        while (_queue.TryDequeue(out var command) || _transferred.TryDequeue(out command))
        {
            _executor.Execute(command!);

            if (_clock.GetElapsedTime(startedAt) >= _quantum)
                break;
        }
    }

    private sealed class QuantumCommand : ICommand
    {
        private readonly MatchSlot _slot;

        public QuantumCommand(MatchSlot slot) => _slot = slot;

        public void Execute() => _slot.ExecuteQuantum();
    }
}
