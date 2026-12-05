using SpaceBattle.Lib;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Tests.Runtime;

public class MatchSlotTests
{
    [Fact]
    public void Executes_all_commands()
    {
        var executed = 0;
        var slot = CreateSlot();
        slot.Receive(new ActionCommand(() => executed++));
        slot.Receive(new ActionCommand(() => executed++));

        slot.Execute();

        Assert.Equal(2, executed);
        Assert.False(slot.HasWork);
    }

    [Fact]
    public void Stops_when_quantum_is_exhausted()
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

        slot.Execute();

        Assert.Equal(1, executed);
        Assert.True(slot.HasWork);
    }

    [Fact]
    public void Scope_wrapper_is_applied_once_per_quantum()
    {
        var calls = 0;
        var slot = CreateSlot(scope: command => new ActionCommand(() =>
        {
            calls++;
            command.Execute();
        }));
        slot.Receive(new ActionCommand(() => { }));

        slot.Execute();

        Assert.Equal(1, calls);
    }

    [Fact]
    public void Empty_slot_does_nothing()
    {
        var slot = CreateSlot();

        slot.Execute();

        Assert.False(slot.HasWork);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Invalid_quantum_throws(int seconds)
    {
        var clock = new ManualTimeProvider();
        var executor = new CommandExecutor(new RecordingErrorHandler());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new MatchSlot("m1", 4, TimeSpan.FromSeconds(seconds), clock, executor));
    }

    private static MatchSlot CreateSlot(Func<ICommand, ICommand>? scope = null) =>
        new(
            "m1",
            8,
            TimeSpan.FromSeconds(1),
            new ManualTimeProvider(),
            new CommandExecutor(new RecordingErrorHandler()),
            scope);
}
