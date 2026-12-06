using SpaceBattle.Lib;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Tests.Runtime;

namespace SpaceBattle.Tests.Server;

public class WorkerDeliveryTests
{
    private readonly CommandExecutor _executor = new(new RecordingErrorHandler());

    private MatchWorker Worker(int capacity = 8) => new([], _executor, capacity);

    private MatchSlot Slot(string id, int capacity = 1, Func<ICommand, ICommand>? scope = null) =>
        new(id, capacity, TimeSpan.FromSeconds(1), TimeProvider.System, _executor, scope);

    [Fact]
    public void Full_slot_preserves_fifo_across_iterations_and_drain()
    {
        var worker = Worker(8);
        worker.AddSlot(Slot("m", 1));
        var log = new List<int>();
        foreach (var number in Enumerable.Range(1, 5))
            Assert.Equal(RoutingResult.Accepted, worker.TryEnqueue("m", new ActionCommand(() => log.Add(number))));

        worker.RunIteration(TimeSpan.Zero);
        Assert.Equal(new[] { 1 }, log);
        worker.Drain();
        Assert.Equal(Enumerable.Range(1, 5), log);
    }
}
