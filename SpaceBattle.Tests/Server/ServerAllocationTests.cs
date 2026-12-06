using Moq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Tests.Runtime;

namespace SpaceBattle.Tests.Server;

public class ServerAllocationTests
{
    private readonly CommandExecutor _executor = new(new RecordingErrorHandler());

    private MatchWorker Worker(int capacity = 8) => new([], _executor, capacity);

    private MatchSlot Slot(string id, int capacity = 1, Func<ICommand, ICommand>? scope = null) =>
        new(id, capacity, TimeSpan.FromSeconds(1), TimeProvider.System, _executor, scope);

    [Fact]
    public void Least_loaded_placement_counts_capacity_per_worker_and_retries_are_idempotent()
    {
        var first = Worker();
        var second = Worker();
        var pool = new ServerPool([new("B", 1, Worker()), new("A", 1, first, second)]);
        Assert.Equal("A", pool.TryAllocate(Slot("1")));
        Assert.Equal("A", pool.TryAllocate(Slot("1")));
        Assert.Equal("B", pool.TryAllocate(Slot("2")));
        Assert.Equal("A", pool.TryAllocate(Slot("3")));
        Assert.Equal(1, first.SlotCount);
        Assert.Equal(1, second.SlotCount);
        Assert.Null(pool.TryAllocate(Slot("4")));
        Assert.Equal("B", pool.FindHost("2"));
        Assert.True(pool.Release("2"));
        Assert.Null(pool.FindHost("2"));
        Assert.False(pool.Release("2"));
        Assert.Equal("B", pool.TryAllocate(Slot("4")));
    }

    [Fact]
    public void Parallel_allocations_never_exceed_total_capacity()
    {
        var pool = new ServerPool([new("A", 2, Worker()), new("B", 2, Worker())]);
        var allocated = Enumerable.Range(0, 30).AsParallel().Select(i => pool.TryAllocate(Slot(i.ToString())))
            .Where(id => id is not null).ToList();
        Assert.Equal(2, allocated.Count(id => id == "A"));
        Assert.Equal(2, allocated.Count(id => id == "B"));
    }

    [Fact]
    public void Invalid_cluster_and_full_custom_target_are_rejected()
    {
        var worker = Worker();
        Assert.Throws<ArgumentException>(() => new ServerPool([new("A", 1)]));
        Assert.Throws<ArgumentException>(() => new ServerPool([new("A", 1, worker, worker)]));
        var forced = new Mock<IServerAllocationStrategy>();
        forced.Setup(s => s.Select(It.IsAny<IEnumerable<ServerLoad>>())).Returns("A");
        var pool = new ServerPool([new("A", 1, worker)], forced.Object);
        pool.TryAllocate(Slot("m"));
        Assert.Throws<InvalidOperationException>(() => pool.TryAllocate(Slot("n")));
    }

    [Fact]
    public void Ring_is_deterministic_and_only_the_added_or_removed_node_moves_keys()
    {
        var oldRing = new HashRing(["A", "B"]);
        var newRing = new HashRing(["B", "C", "A"]);
        var reversed = new HashRing(["B", "A"]);
        var keys = Enumerable.Range(0, 1000).Select(i => $"match-{i}").ToArray();
        foreach (var key in keys)
        {
            var oldOwner = oldRing.Owner(key);
            Assert.Equal(oldOwner, reversed.Owner(key));
            var newOwner = newRing.Owner(key);
            if (oldOwner != newOwner)
                Assert.Equal("C", newOwner);
        }
        Assert.Equal(new[] { "A", "B", "C" }, keys.Select(newRing.Owner).Distinct().Order());
        Assert.Throws<ArgumentException>(() => new HashRing([]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HashRing(["A"], 0));
    }
}
