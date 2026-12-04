namespace SpaceBattle.Lib.Runtime;

public sealed class CommandQueue
{
    private readonly ICommand?[] _items;
    private readonly int _capacity;
    private int _head;
    private int _tail;
    private int _count;

    public CommandQueue(int capacity)
    {
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");

        _capacity = capacity;
        _items = new ICommand?[capacity];
    }

    public int Count => Volatile.Read(ref _count);

    public bool IsEmpty => Volatile.Read(ref _count) == 0;

    public bool TryEnqueue(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (Volatile.Read(ref _count) == _capacity)
            return false;

        var tail = Volatile.Read(ref _tail);
        _items[tail] = command;
        Volatile.Write(ref _tail, (tail + 1) % _capacity);
        Interlocked.Increment(ref _count);
        return true;
    }

    public bool TryDequeue(out ICommand? command)
    {
        if (Volatile.Read(ref _count) == 0)
        {
            command = null;
            return false;
        }

        var head = Volatile.Read(ref _head);
        command = _items[head];
        _items[head] = null;
        Volatile.Write(ref _head, (head + 1) % _capacity);
        Interlocked.Decrement(ref _count);
        return true;
    }
}
