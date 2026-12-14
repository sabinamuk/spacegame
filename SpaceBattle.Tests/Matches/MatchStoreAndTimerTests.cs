using SpaceBattle.Lib;
using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Tests.Matches;

public class MatchStoreAndTimerTests
{
    [Fact]
    public void Register_duplicate_match_throws()
    {
        var feature = new MatchFeature();
        var match = MatchFactory.Create("m1", "p1", "p2");
        feature.Store.Register(match);

        Assert.Throws<InvalidOperationException>(() => feature.Store.Register(match));
    }

    [Fact]
    public void Unknown_match_lookups_throw()
    {
        var feature = new MatchFeature();

        Assert.Throws<KeyNotFoundException>(() => feature.Store.GetMatch("x"));
        Assert.Throws<KeyNotFoundException>(() => feature.Store.GetPlayers("x"));
        Assert.Throws<KeyNotFoundException>(() => feature.Store.GetPlayer("x", "p"));
        Assert.Throws<KeyNotFoundException>(() => feature.Store.GetStatus("x"));
        Assert.False(feature.Store.ContainsPlayer("x", "p"));
    }

    [Fact]
    public void Store_returns_players_and_checks_membership()
    {
        var feature = new MatchFeature();
        feature.CreateMatch("m1", "p1", "p2");

        Assert.Equal(2, feature.Store.GetPlayers("m1").Count);
        Assert.True(feature.Store.ContainsPlayer("m1", "p1"));
        Assert.Equal("p1", feature.Store.GetPlayer("m1", "p1").PlayerId);

        Assert.Throws<KeyNotFoundException>(() => feature.Store.GetPlayer("m1", "p9"));
    }

    [Fact]
    public void Timer_schedules_replaces_and_cancels()
    {
        var scheduler = new SpaceBattle.Lib.Runtime.VirtualScheduler();
        var timer = new MatchTimer(scheduler);
        var first = new EmptyCommand();
        var second = new EmptyCommand();

        timer.Schedule("m1", TimeSpan.FromSeconds(1), first);
        Assert.Equal(1, scheduler.Pending);

        timer.Schedule("m1", TimeSpan.FromSeconds(1), second);
        Assert.Equal(1, scheduler.Pending);

        timer.Cancel("m1");
        Assert.Equal(0, scheduler.Pending);

        timer.Cancel("m1");
        timer.Cancel("unknown");
    }

    [Fact]
    public void Event_bus_delivers_to_all_subscribers()
    {
        var bus = new EventBus();
        var calls = 0;
        var handler = new CountingHandler(() => calls++);

        bus.Publish(new MatchStarted("m1"));
        bus.Subscribe<MatchStarted>(handler);
        bus.Subscribe<MatchStarted>(handler);
        bus.Publish(new MatchStarted("m1"));

        Assert.Equal(2, calls);
    }

    private sealed class CountingHandler : IEventHandler
    {
        private readonly Action _action;

        public CountingHandler(Action action) => _action = action;

        public void Handle(IEvent domainEvent) => _action();
    }
}
