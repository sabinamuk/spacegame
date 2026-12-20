using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Tests.Runtime;

public class MatchSchedulerTests
{
    [Fact]
    public void Skips_slots_without_work()
    {
        var slot = new MatchSlot(
            "m1",
            8,
            TimeSpan.FromSeconds(1),
            new ManualTimeProvider(),
            new CommandExecutor(new RecordingErrorHandler()));

        var scheduler = new MatchScheduler();
        scheduler.NotifyReady(slot);

        Assert.False(scheduler.TryRunNext());
        Assert.False(scheduler.HasWork);
    }

    [Fact]
    public void Skips_slot_that_loses_work_after_being_enqueued()
    {
        var slot = CreateSlot("m1", () => { });
        var scheduler = new MatchScheduler();
        scheduler.NotifyReady(slot);
        slot.Execute();

        Assert.False(scheduler.TryRunNext());
        Assert.False(scheduler.HasWork);
    }

    [Fact]
    public void Runs_one_slot_per_call()
    {
        var first = 0;
        var second = 0;
        var scheduler = new MatchScheduler();
        scheduler.NotifyReady(CreateSlot("m1", () => first++));
        scheduler.NotifyReady(CreateSlot("m2", () => second++));

        Assert.True(scheduler.TryRunNext());
        Assert.True(scheduler.TryRunNext());
        Assert.False(scheduler.TryRunNext());

        Assert.Equal(1, first);
        Assert.Equal(1, second);
    }

    [Fact]
    public void Reschedules_slot_with_remaining_work()
    {
        var clock = new ManualTimeProvider();
        var executor = new CommandExecutor(new RecordingErrorHandler());
        var slot = new MatchSlot("m1", 8, TimeSpan.FromSeconds(1), clock, executor);
        var executed = 0;

        slot.Receive(new ActionCommand(() =>
        {
            executed++;
            clock.Advance(TimeSpan.FromSeconds(2));
        }));
        slot.Receive(new ActionCommand(() => executed++));

        var scheduler = new MatchScheduler();
        scheduler.NotifyReady(slot);

        Assert.True(scheduler.TryRunNext());
        Assert.Equal(1, executed);

        Assert.True(scheduler.TryRunNext());
        Assert.Equal(2, executed);
        Assert.False(scheduler.TryRunNext());
    }

    private static MatchSlot CreateSlot(string matchId, Action action)
    {
        var slot = new MatchSlot(
            matchId,
            8,
            TimeSpan.FromSeconds(1),
            new ManualTimeProvider(),
            new CommandExecutor(new RecordingErrorHandler()));

        slot.Receive(new ActionCommand(action));
        return slot;
    }
}
