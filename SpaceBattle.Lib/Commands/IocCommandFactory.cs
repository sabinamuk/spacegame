namespace SpaceBattle.Lib.Commands;

public sealed class IocCommandFactory : ICommandFactory
{
    public ICommand Create(string name, params object[] args) => App.Ioc.Resolve<ICommand>(name, args);
}
