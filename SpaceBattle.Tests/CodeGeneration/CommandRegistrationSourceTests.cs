using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;

namespace SpaceBattle.Tests.CodeGeneration;

public class CommandRegistrationSourceTests
{
    [Fact]
    public void Renders_command_and_constructor_arguments()
    {
        var source = new CommandRegistrationGenerator().GenerateSource(typeof(SampleCommand));

        Assert.Contains("Commands.SpaceBattle_Tests_CodeGeneration_SampleCommand", source);
        Assert.Contains("new SpaceBattle.Tests.CodeGeneration.SampleCommand((SpaceBattle.Lib.ICommandReceiver)args[0])", source);
    }

    [Fact]
    public void Renders_parameterless_command()
    {
        var source = new CommandRegistrationGenerator().GenerateSource(typeof(EmptyCommand));

        Assert.Contains("Commands.SpaceBattle_Lib_EmptyCommand", source);
        Assert.Contains("new SpaceBattle.Lib.EmptyCommand()", source);
    }

    [Fact]
    public void Rejects_type_that_is_not_a_command()
    {
        Assert.Throws<ArgumentException>(
            () => new CommandRegistrationGenerator().GenerateSource(typeof(NotACommand)));
    }

    [Fact]
    public void Rejects_command_with_non_interface_parameter()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => new CommandRegistrationGenerator().GenerateSource(typeof(BadParameterCommand)));

        Assert.Contains("not an interface", error.Message);
    }
}
