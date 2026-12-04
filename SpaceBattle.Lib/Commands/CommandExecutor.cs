namespace SpaceBattle.Lib.Commands;

public sealed class CommandExecutor
{
    private readonly ICommandErrorHandler _errorHandler;

    public CommandExecutor(ICommandErrorHandler errorHandler)
    {
        ArgumentNullException.ThrowIfNull(errorHandler);
        _errorHandler = errorHandler;
    }

    public void Execute(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        try
        {
            command.Execute();
        }
        catch (Exception error)
        {
            _errorHandler.Handle(command, error);
        }
    }
}
