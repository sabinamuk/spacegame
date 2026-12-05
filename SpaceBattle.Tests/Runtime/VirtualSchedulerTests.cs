using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Tests.Runtime;

public class VirtualSchedulerTests
{
    [Fact]
    public void Fires_commands_when_time_comes()
    {
        var executed = new List<string>();
        var scheduler = new VirtualScheduler();
        scheduler.Schedule(TimeSpan.FromSeconds(1), new ActionCommand(() => executed.Add("first")));
        scheduler.Schedule(TimeSpan.FromSeconds(2), new ActionCommand(() => executed.Add("second")));

        scheduler.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(new[] { "first" }, executed);
        Assert.Equal(1, scheduler.Pending);

        scheduler.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(new[] { "first", "second" }, executed);
        Assert.Equal(0, scheduler.Pending);
    }

    [Fact]
    public void Cancel_removes_scheduled_command()
    {
        var executed = 0;
        var command = new ActionCommand(() => executed++);
        var scheduler = new VirtualScheduler();
        scheduler.Schedule(TimeSpan.FromSeconds(1), command);

        scheduler.Cancel(command);
        scheduler.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(0, executed);
    }

    [Fact]
    public void Commands_scheduled_for_same_time_run_in_order()
    {
        var executed = new List<int>();
        var scheduler = new VirtualScheduler();
        scheduler.Schedule(TimeSpan.FromSeconds(1), new ActionCommand(() => executed.Add(1)));
        scheduler.Schedule(TimeSpan.FromSeconds(1), new ActionCommand(() => executed.Add(2)));

        scheduler.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(new[] { 1, 2 }, executed);
    }

    [Fact]
    public void Negative_delay_throws()
    {
        var scheduler = new VirtualScheduler();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => scheduler.Schedule(TimeSpan.FromSeconds(-1), new ActionCommand(() => { })));
    }

    [Fact]
    public void Scheduling_same_command_twice_throws()
    {
        var command = new ActionCommand(() => { });
        var scheduler = new VirtualScheduler();
        scheduler.Schedule(TimeSpan.FromSeconds(1), command);

        Assert.Throws<InvalidOperationException>(
            () => scheduler.Schedule(TimeSpan.FromSeconds(2), command));
    }

    [Fact]
    public void Cancelled_entry_does_not_fire_and_leaves_pending()
    {
        var executed = 0;
        var command = new ActionCommand(() => executed++);
        var scheduler = new VirtualScheduler();
        scheduler.Schedule(TimeSpan.FromSeconds(1), command);
        scheduler.Schedule(TimeSpan.FromSeconds(3), new ActionCommand(() => executed += 10));

        scheduler.Cancel(command);
        Assert.Equal(1, scheduler.Pending);

        scheduler.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(10, executed);
        Assert.Equal(0, scheduler.Pending);
    }

    [Fact]
    public void Negative_advance_throws()
    {
        var scheduler = new VirtualScheduler();

        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.Advance(TimeSpan.FromSeconds(-1)));
    }
}
