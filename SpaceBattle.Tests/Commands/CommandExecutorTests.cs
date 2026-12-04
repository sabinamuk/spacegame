using Moq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Commands;

namespace SpaceBattle.Tests.Commands;

public class CommandExecutorTests
{
    [Fact]
    public void Executes_command()
    {
        var command = new Mock<ICommand>();
        var handler = new Mock<ICommandErrorHandler>();

        new CommandExecutor(handler.Object).Execute(command.Object);

        command.Verify(c => c.Execute(), Times.Once);
        handler.Verify(h => h.Handle(It.IsAny<ICommand>(), It.IsAny<Exception>()), Times.Never);
    }

    [Fact]
    public void Passes_error_to_handler()
    {
        var error = new InvalidOperationException("boom");
        var command = new Mock<ICommand>();
        command.Setup(c => c.Execute()).Throws(error);
        var handler = new Mock<ICommandErrorHandler>();

        new CommandExecutor(handler.Object).Execute(command.Object);

        handler.Verify(h => h.Handle(command.Object, error), Times.Once);
    }

    [Fact]
    public void Null_command_throws()
    {
        var handler = new Mock<ICommandErrorHandler>();

        Assert.Throws<ArgumentNullException>(() => new CommandExecutor(handler.Object).Execute(null!));
    }

    [Fact]
    public void Null_handler_throws()
    {
        Assert.Throws<ArgumentNullException>(() => new CommandExecutor(null!));
    }
}
