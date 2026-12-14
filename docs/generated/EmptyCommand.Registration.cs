// EmptyCommand -> Commands.SpaceBattle_Lib_EmptyCommand
App.Ioc.Resolve<App.ICommand>("IoC.Register", "Commands.SpaceBattle_Lib_EmptyCommand",
    (object[] args) => new SpaceBattle.Lib.EmptyCommand()).Execute();
