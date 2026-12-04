namespace SpaceBattle.Lib.Runtime;

public interface IScheduler
{
    void Schedule(TimeSpan delay, ICommand command);

    void Cancel(ICommand command);

    void Advance(TimeSpan delta);
}

public sealed class VirtualScheduler : IScheduler
{
    private readonly List<Entry> _entries = new();
    private readonly Action<ICommand> _dispatch;
    private TimeSpan _now;
    private long _sequence;

    public VirtualScheduler(Action<ICommand>? dispatch = null)
    {
        _dispatch = dispatch ?? (command => command.Execute());
    }

    public TimeSpan Now => _now;

    public int Pending => _entries.Count;

    public void Schedule(TimeSpan delay, ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (delay < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(delay), "Delay cannot be negative.");

        _entries.Add(new Entry(_now + delay, _sequence++, command));
    }

    public void Cancel(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _entries.RemoveAll(entry => ReferenceEquals(entry.Command, command));
    }

    public void Advance(TimeSpan delta)
    {
        if (delta < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(delta), "Delta cannot be negative.");

        _now += delta;

        while (true)
        {
            var due = _entries
                .Where(entry => entry.Due <= _now)
                .OrderBy(entry => entry.Due)
                .ThenBy(entry => entry.Sequence)
                .FirstOrDefault();

            if (due is null)
                return;

            _entries.Remove(due);
            _dispatch(due.Command);
        }
    }

    private sealed record Entry(TimeSpan Due, long Sequence, ICommand Command);
}
