using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Tests.Runtime;

public class WorkerThreadTests
{
    [Fact]
    public void Soft_stop_drains_queued_commands()
    {
        var executed = 0;
        var worker = CreateWorker(out _, () => executed++);
        var thread = new WorkerThread(worker, "test-worker", TimeSpan.FromMilliseconds(10));

        thread.Start();
        thread.SoftStop();

        Assert.True(thread.Join(TimeSpan.FromSeconds(2)));
        Assert.False(thread.IsAlive);
        Assert.Equal(3, executed);
    }

    [Fact]
    public void Hard_stop_stops_thread()
    {
        var worker = CreateWorker(out _, () => { });
        var thread = new WorkerThread(worker, "test-worker", TimeSpan.FromMilliseconds(10));

        thread.Start();
        thread.HardStop();

        Assert.True(thread.Join(TimeSpan.FromSeconds(2)));
        Assert.False(thread.IsAlive);
    }

    [Fact]
    public void Hard_stop_during_a_quantum_leaves_the_next_batch_for_transfer()
    {
        var executor = new CommandExecutor(new RecordingErrorHandler());
        var slot = new MatchSlot("m", 1, TimeSpan.FromSeconds(1), new ManualTimeProvider(), executor);
        var worker = new MatchWorker([slot], executor, batchSize: 1);
        var thread = new WorkerThread(worker);
        var remaining = 0;
        worker.TryEnqueue("m", new ActionCommand(thread.HardStop));
        worker.TryEnqueue("m", new ActionCommand(() => remaining++));

        thread.Start();

        Assert.True(thread.Join(TimeSpan.FromSeconds(5)));
        Assert.Equal(0, remaining);
        worker.Drain();
        Assert.Equal(1, remaining);
    }

    [Fact]
    public void Join_returns_false_while_thread_is_running()
    {
        var worker = CreateWorker(out _, () => { });
        var thread = new WorkerThread(worker, "test-worker", TimeSpan.FromMilliseconds(500));

        thread.Start();
        var joined = thread.Join(TimeSpan.FromMilliseconds(10));

        thread.HardStop();
        thread.Join(TimeSpan.FromSeconds(2));

        Assert.False(joined);
    }

    [Fact]
    public void Null_worker_throws()
    {
        Assert.Throws<ArgumentNullException>(() => new WorkerThread(null!));
    }

    private static MatchWorker CreateWorker(out MatchSlot slot, Action action)
    {
        slot = new MatchSlot(
            "m1",
            16,
            TimeSpan.FromSeconds(1),
            new ManualTimeProvider(),
            new CommandExecutor(new RecordingErrorHandler()));

        var worker = new MatchWorker(new[] { slot }, new CommandExecutor(new RecordingErrorHandler()), 16);

        worker.TryEnqueue("m1", new ActionCommand(action));
        worker.TryEnqueue("m1", new ActionCommand(action));
        worker.TryEnqueue("m1", new ActionCommand(action));

        return worker;
    }
}
