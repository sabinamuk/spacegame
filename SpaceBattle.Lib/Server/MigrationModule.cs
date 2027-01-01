using SpaceBattle.Lib.CodeGeneration;

namespace SpaceBattle.Lib.Server;

public static class MigrationModule
{
    public static void Register()
    {
        new CommandRegistrationGenerator().Register(typeof(MigrationModule).Assembly,
            type => type.Namespace == typeof(MigrationModule).Namespace);

        App.Ioc.Resolve<App.ICommand>("IoC.Register", "Specs.MatchMigration", (object[] _) => new[]
        {
            "Commands.PauseMatchCommand",
            "Commands.AllocateTargetServerCommand",
            "Commands.RestoreMatchCommand",
            "Commands.ResumeMatchCommand",
            "Commands.FinishMigrationCommand"
        }).Execute();

        App.Ioc.Resolve<App.ICommand>("IoC.Register", "Commands.MatchMigration",
            (object[] args) => new CreateMacroCommandStrategy("MatchMigration").Resolve(args)).Execute();
    }
}
