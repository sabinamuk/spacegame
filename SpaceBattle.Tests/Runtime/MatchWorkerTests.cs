using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;

namespace SpaceBattle.Tests.Runtime;

public class MatchWorkerTests
{
    [Fact]
    public void Unknown_match_is_not_found()
    {
        var worker = CreateWorker(out _);

        var result = worker.TryEnqueue("unknown", new ActionCommand(() => { }));

        Assert.Equal(RoutingResult.MatchNotFound, result);
    }

    [Fact]
    public void Accepted_command_reaches_slot()
    {
        var worker = CreateWorker(out _);
        var executed = 0;

        var result = worker.TryEnqueue("m1", new ActionCommand(() => executed++));
        worker.RunIteration(TimeSpan.Zero);

        Assert.Equal(RoutingResult.Accepted, result);
        Assert.Equal(1, executed);
    }

    [Fact]
    public void Full_inbox_returns_queue_full()
    {
        var worker = CreateWorker(out _, inboxCapacity: 1, batchSize: 1);

        Assert.Equal(RoutingResult.Accepted, worker.TryEnqueue("m1", new ActionCommand(() => { })));
        Assert.Equal(RoutingResult.QueueFull, worker.TryEnqueue("m1", new ActionCommand(() => { })));
    }

    [Fact]
    public void Duplicate_slot_is_rejected()
    {
        var worker = CreateWorker(out var slot);

        Assert.Throws<InvalidOperationException>(() => worker.AddSlot(slot));
    }

    [Fact]
    public void Command_exception_is_handled_and_worker_continues()
    {
        var handler = new RecordingErrorHandler();
        var worker = CreateWorker(out _, handler: handler);
        var executed = 0;

        worker.TryEnqueue("m1", new ThrowingCommand());
        worker.TryEnqueue("m1", new ActionCommand(() => executed++));
        worker.RunIteration(TimeSpan.Zero);

        Assert.Single(handler.Errors);
        Assert.Equal(1, executed);
    }

    [Fact]
    public void Drain_executes_queued_commands()
    {
        var worker = CreateWorker(out _, inboxCapacity: 16, batchSize: 1);
        var executed = 0;

        worker.TryEnqueue("m1", new ActionCommand(() => executed++));
        worker.TryEnqueue("m1", new ActionCommand(() => executed++));

        worker.Drain();

        Assert.Equal(2, executed);
    }

    [Fact]
    public void Idle_worker_wakes_on_input_and_executes_it_in_the_next_quantum()
    {
        var worker = CreateWorker(out _);
        var executed = 0;
        var idle = new Thread(() => worker.RunIteration(TimeSpan.FromSeconds(30))) { IsBackground = true };
        idle.Start();

        // Sending before the worker enters its wait exercises a different path.
        Assert.True(SpinWait.SpinUntil(
            () => idle.ThreadState.HasFlag(ThreadState.WaitSleepJoin), TimeSpan.FromSeconds(5)));
        Assert.Equal(RoutingResult.Accepted, worker.TryEnqueue("m1", new ActionCommand(() => executed++)));
        Assert.True(idle.Join(TimeSpan.FromSeconds(5)));
        Assert.Equal(0, executed);

        worker.RunIteration(TimeSpan.Zero);
        Assert.Equal(1, executed);
    }

    [Fact]
    public void Idle_timeout_leaves_the_worker_ready_for_new_input()
    {
        var worker = CreateWorker(out _);
        var executed = false;

        worker.RunIteration(TimeSpan.FromMilliseconds(1));
        worker.TryEnqueue("m1", new ActionCommand(() => executed = true));
        worker.Drain();

        Assert.True(executed);
    }

    private static MatchWorker CreateWorker(
        out MatchSlot slot,
        int inboxCapacity = 8,
        int batchSize = 8,
        RecordingErrorHandler? handler = null)
    {
        handler ??= new RecordingErrorHandler();
        slot = new MatchSlot(
            "m1",
            16,
            TimeSpan.FromSeconds(1),
            new ManualTimeProvider(),
            new CommandExecutor(handler));

        return new MatchWorker(new[] { slot }, new CommandExecutor(handler), inboxCapacity, batchSize);
    }
}
