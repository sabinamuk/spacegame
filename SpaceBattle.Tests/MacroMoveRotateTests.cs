using Moq;
using SpaceBattle.Lib;
using Ioc = App.Ioc;

namespace SpaceBattle.Tests;

public class MacroMoveRotateTests
{
    public MacroMoveRotateTests()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
    }

    [Fact]
    public void MacroMove_Throws_When_Specs_Missing()
    {
        new RegisterIoCDependencyMacroMoveRotate().Execute();

        Assert.ThrowsAny<Exception>(() => Ioc.Resolve<ICommand>("Macro.Move"));
    }

    [Fact]
    public void Macro_Throws_When_Command_Not_Found()
    {
        Ioc.Resolve<App.ICommand>("IoC.Register", "Specs.Move",
            (object[] _) => new List<string> { "Commands.NotExists" }
        ).Execute();

        new RegisterIoCDependencyMacroMoveRotate().Execute();

        Assert.ThrowsAny<Exception>(() => Ioc.Resolve<ICommand>("Macro.Move"));
    }

    [Fact]
    public void MacroRotate_Resolves_Registered_Command()
    {
        Ioc.Resolve<App.ICommand>("IoC.Register", "Specs.Rotate",
            (object[] _) => new List<string> { "Commands.Rotate" }
        ).Execute();
        Ioc.Resolve<App.ICommand>("IoC.Register", "Commands.Rotate",
            (object[] _) => new Mock<ICommand>().Object
        ).Execute();

        new RegisterIoCDependencyMacroMoveRotate().Execute();

        Assert.IsType<MacroCommand>(Ioc.Resolve<ICommand>("Macro.Rotate"));
    }
}
