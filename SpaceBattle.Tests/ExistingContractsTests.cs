using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Tests.Runtime;

namespace SpaceBattle.Tests;

public class ExistingContractsTests
{
    [Fact]
    public void Collision_adapter_reads_the_current_object_velocity()
    {
        var bag = new Dictionary<string, object> { ["velocity"] = new Vector(-1, 2) };
        var adapter = new CollidableAdapter(bag);
        Assert.Equal(new Vector(-1, 2), adapter.GetVelocity());
        bag["velocity"] = new Vector(0, 0);
        Assert.Equal(new Vector(0, 0), adapter.GetVelocity());
    }

    [Fact]
    public void Vectors_of_different_dimensions_cannot_be_equal()
    {
        Assert.False(new Vector(1, 2).Equals(new Vector(1, 2, 0)));
    }

    [Fact]
    public void Quantum_switches_to_the_scope_supplied_by_the_match()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
        App.Ioc.Resolve<App.ICommand>("IoC.Register", "Tests.MatchId", (object[] _) => "first").Execute();
        var other = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", other).Execute();
        App.Ioc.Resolve<App.ICommand>("IoC.Register", "Tests.MatchId", (object[] _) => "second").Execute();

        var seen = new List<string>();
        var read = new ActionCommand(() => seen.Add(App.Ioc.Resolve<string>("Tests.MatchId")));
        new ScopeCommand(scope, read).Execute();
        new ScopeCommand(other, read).Execute();
        Assert.Equal(new[] { "first", "second" }, seen);
    }

    [Fact]
    public void Assembly_registration_selects_only_requested_commands()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
        var keys = new CommandRegistrationGenerator().Register(typeof(MoveCommand).Assembly,
            t => t == typeof(MoveCommand) || t == typeof(EmptyCommand));
        Assert.Contains("Commands.MoveCommand", keys);
        Assert.DoesNotContain("Commands.RotateCommand", keys);
        Assert.IsType<EmptyCommand>(new IocCommandFactory().Create("Commands.EmptyCommand"));
    }
}
