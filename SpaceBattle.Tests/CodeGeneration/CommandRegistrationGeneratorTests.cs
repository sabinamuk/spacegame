using Moq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Commands;
using Ioc = App.Ioc;

namespace SpaceBattle.Tests.CodeGeneration;

public sealed class SampleCommand : ICommand
{
    private readonly ICommandReceiver _receiver;

    public SampleCommand(ICommandReceiver receiver) => _receiver = receiver;

    public void Execute() => _receiver.Receive(new EmptyCommand());
}

public sealed class BadParameterCommand : ICommand
{
    public BadParameterCommand(int value) => Value = value;

    public int Value { get; }

    public void Execute() { }
}

public sealed class TwoConstructorsCommand : ICommand
{
    public TwoConstructorsCommand(ICommandReceiver receiver) => Receiver = receiver;

    public TwoConstructorsCommand(ICommandReceiver receiver, int value)
    {
        Receiver = receiver;
        Value = value;
    }

    public ICommandReceiver? Receiver { get; }

    public int Value { get; }

    public void Execute() { }
}

public sealed class NotACommand
{
}

public class CommandRegistrationGeneratorTests
{
    public CommandRegistrationGeneratorTests()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
    }

    [Fact]
    public void Registers_command_by_full_and_short_name()
    {
        var registered = new CommandRegistrationGenerator().Register(new[] { typeof(SampleCommand) });

        Assert.Contains("Commands.SpaceBattle_Tests_CodeGeneration_SampleCommand", registered);
        Assert.Contains("Commands.SampleCommand", registered);
    }

    [Fact]
    public void Resolves_registered_command()
    {
        new CommandRegistrationGenerator().Register(new[] { typeof(SampleCommand) });
        var receiver = new Mock<ICommandReceiver>();

        var command = Ioc.Resolve<ICommand>("Commands.SampleCommand", receiver.Object);

        Assert.IsType<SampleCommand>(command);
    }

    [Fact]
    public void Command_factory_creates_registered_command()
    {
        new CommandRegistrationGenerator().Register(new[] { typeof(SampleCommand) });
        var receiver = new Mock<ICommandReceiver>();

        var command = new IocCommandFactory().Create("Commands.SampleCommand", receiver.Object);

        Assert.IsType<SampleCommand>(command);
    }

    [Fact]
    public void Non_interface_parameter_fails()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => new CommandRegistrationGenerator().Register(new[] { typeof(BadParameterCommand) }));

        Assert.Contains("not an interface", error.Message);
    }

    [Fact]
    public void Multiple_constructors_fail()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => new CommandRegistrationGenerator().Register(new[] { typeof(TwoConstructorsCommand) }));

        Assert.Contains("exactly one public constructor", error.Message);
    }

    [Fact]
    public void Non_command_types_are_ignored()
    {
        var registered = new CommandRegistrationGenerator().Register(new[] { typeof(NotACommand) });

        Assert.Empty(registered);
    }
}
