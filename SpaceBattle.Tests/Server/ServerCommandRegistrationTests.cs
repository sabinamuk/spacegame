using SpaceBattle.Lib;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Values;
using SpaceBattle.Tests.Runtime;

namespace SpaceBattle.Tests.Server;

public class ServerCommandRegistrationTests
{
    [Fact]
    public void Ship_rotation_macro_executes_the_configured_commands_in_order()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
        var log = new List<string>();
        Register("Specs.Rotate", _ => new[] { "Test.Turn", "Test.Notify" });
        Register("Test.Turn", _ => new ActionCommand(() => log.Add("turned")));
        Register("Test.Notify", _ => new ActionCommand(() => log.Add("notified")));
        new RegisterIoCDependencyMacroMoveRotate().Execute();
        App.Ioc.Resolve<ICommand>("Macro.Rotate").Execute();
        Assert.Equal(new[] { "turned", "notified" }, log);

        static void Register(string key, Func<object[], object> factory) =>
            App.Ioc.Resolve<App.ICommand>("IoC.Register", key, factory).Execute();
    }

    [Fact]
    public void Shot_registration_assigns_distinct_projectile_ids()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
        new RegisterIoCDependencyShootCommand().Execute();

        string Next() => new ProjectileId(App.Ioc.Resolve<string>("Torpedo.NewId")).ToString();
        var first = Next();
        var second = Next();
        Assert.True(Guid.TryParse(first, out _));
        Assert.True(Guid.TryParse(second, out _));
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Empty_match_id_cannot_be_hosted()
    {
        var executor = new CommandExecutor(new RecordingErrorHandler());
        Assert.Throws<ArgumentException>(() =>
            new MatchSlot(" ", 1, TimeSpan.FromSeconds(1), TimeProvider.System, executor));
    }

    [Fact]
    public void Timer_cancellation_can_be_retried_before_time_advances()
    {
        var scheduler = new VirtualScheduler();
        var timer = new EmptyCommand();
        scheduler.Schedule(TimeSpan.FromSeconds(1), timer);
        scheduler.Cancel(timer);
        scheduler.Cancel(timer);
        scheduler.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(0, scheduler.Pending);
        Assert.Equal(TimeSpan.FromSeconds(2), scheduler.Now);
    }
}
