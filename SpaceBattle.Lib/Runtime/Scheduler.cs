namespace SpaceBattle.Lib.Runtime;

public interface IScheduler
{
    void Schedule(TimeSpan delay, ICommand command);

    void Cancel(ICommand command);

    void Advance(TimeSpan delta);
}

public interface IScheduledTimeProvider
{
    TimeSpan GetRemainingTime(ICommand command);
}

/// Почему приоритетная очередь, а не сортировка на каждом шаге: первый вариант
/// сканировал и сортировал все таймеры при каждом, что даёт
/// O(n² log n) на n сработавших таймеров. В матче таймеров мало, но квадратичное
/// поведение — случайное, а не осознанное. Куча даёт O(log n) на постановку и
/// срабатывание.
/// Отмена ленивая: запись помечается и пропускается в момент срабатывания, поэтому
/// Cancel стоит O(1), а устаревшая запись уходит из кучи сама.
/// Один экземпляр команды можно запланировать только один раз: повторная постановка
/// той же команды — ошибка, а не вторая копия таймера.

public sealed class VirtualScheduler : IScheduler, IScheduledTimeProvider
{
    private readonly PriorityQueue<Entry, (TimeSpan Due, long Sequence)> _queue = new();
    private readonly Dictionary<ICommand, Entry> _entries = new(ReferenceEqualityComparer.Instance);
    private readonly Action<ICommand> _dispatch;
    private TimeSpan _now;
    private long _sequence;

    public VirtualScheduler(Action<ICommand>? dispatch = null)
    {
        _dispatch = dispatch ?? (command => command.Execute());
    }

    public TimeSpan Now => _now;

    public int Pending => _entries.Count;

    public TimeSpan GetRemainingTime(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        return _entries.TryGetValue(command, out var entry)
            ? entry.Due - _now
            : throw new KeyNotFoundException("The command is not scheduled.");
    }

    public void Schedule(TimeSpan delay, ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (delay < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(delay), "Delay cannot be negative.");

        if (_entries.ContainsKey(command))
            throw new InvalidOperationException("Command is already scheduled.");

        var entry = new Entry(_now + delay, _sequence++, command);
        _entries.Add(command, entry);
        _queue.Enqueue(entry, (entry.Due, entry.Sequence));
    }

    public void Cancel(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_entries.Remove(command, out var entry))
            return;

        entry.Cancelled = true;
    }

    public void Advance(TimeSpan delta)
    {
        if (delta < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(delta), "Delta cannot be negative.");

        _now += delta;

        while (_queue.TryPeek(out var entry, out var priority) && priority.Due <= _now)
        {
            _queue.Dequeue();

            if (entry.Cancelled)
                continue;

            _entries.Remove(entry.Command);
            _dispatch(entry.Command);
        }
    }

    private sealed class Entry
    {
        public Entry(TimeSpan due, long sequence, ICommand command)
        {
            Due = due;
            Sequence = sequence;
            Command = command;
        }

        public TimeSpan Due { get; }

        public long Sequence { get; }

        public ICommand Command { get; }

        public bool Cancelled { get; set; }
    }
}
