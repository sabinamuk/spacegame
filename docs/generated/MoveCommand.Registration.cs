// MoveCommand -> Commands.SpaceBattle_Lib_MoveCommand
App.Ioc.Resolve<App.ICommand>("IoC.Register", "Commands.SpaceBattle_Lib_MoveCommand",
    (object[] args) => new SpaceBattle.Lib.MoveCommand((IMovable)args[0])).Execute();
