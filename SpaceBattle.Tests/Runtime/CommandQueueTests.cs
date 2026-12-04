using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Tests.Runtime;

public class CommandQueueTests
{
    [Fact]
    public void Dequeues_in_fifo_order()
    {
        var queue = new CommandQueue(4);
        var first = new ActionCommand(() => { });
        var second = new ActionCommand(() => { });

        Assert.True(queue.TryEnqueue(first));
        Assert.True(queue.TryEnqueue(second));

        Assert.True(queue.TryDequeue(out var firstOut));
        Assert.Same(first, firstOut);
        Assert.True(queue.TryDequeue(out var secondOut));
        Assert.Same(second, secondOut);
        Assert.False(queue.TryDequeue(out _));
    }

    [Fact]
    public void Rejects_when_full()
    {
        var queue = new CommandQueue(2);

        Assert.True(queue.TryEnqueue(new ActionCommand(() => { })));
        Assert.True(queue.TryEnqueue(new ActionCommand(() => { })));
        Assert.False(queue.TryEnqueue(new ActionCommand(() => { })));
    }

    [Fact]
    public void Count_tracks_items()
    {
        var queue = new CommandQueue(3);

        queue.TryEnqueue(new ActionCommand(() => { }));
        queue.TryEnqueue(new ActionCommand(() => { }));

        Assert.Equal(2, queue.Count);
        Assert.False(queue.IsEmpty);

        queue.TryDequeue(out _);

        Assert.Equal(1, queue.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Invalid_capacity_throws(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CommandQueue(capacity));
    }
}
