namespace SpaceBattle.Lib.Runtime;

public sealed class ScopeCommand : ICommand
{
    private readonly object _scope;
    private readonly ICommand _inner;

    public ScopeCommand(object scope, ICommand inner)
    {
        _scope = scope ?? throw new ArgumentNullException(nameof(scope));
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public void Execute()
    {
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", _scope).Execute();
        _inner.Execute();
    }
}
