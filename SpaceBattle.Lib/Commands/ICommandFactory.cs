namespace SpaceBattle.Lib.Commands;

public interface ICommandFactory
{
    ICommand Create(string name, params object[] args);
}
