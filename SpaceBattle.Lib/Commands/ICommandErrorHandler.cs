namespace SpaceBattle.Lib.Commands;

public interface ICommandErrorHandler
{
    void Handle(ICommand command, Exception error);
}
