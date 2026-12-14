namespace SpaceBattle.Lib.Matches;

public static class MatchAdapters
{
    public static void RegisterPropertyStrategies()
    {
        Register<IMatch>();
        Register<IMatchPlayer>();
        Register<IMatchStatusView>();
    }

    private static void Register<T>()
    {
        foreach (var property in typeof(T).GetProperties())
        {
            var key = $"Properties.{typeof(T).FullName}.{property.Name}";
            var name = property.Name;

            App.Ioc.Resolve<App.ICommand>("IoC.Register", key,
                (object[] args) => ((IDictionary<string, object>)args[0])[name]).Execute();

            App.Ioc.Resolve<App.ICommand>("IoC.Register", key + ".Set",
                (object[] args) =>
                {
                    ((IDictionary<string, object>)args[0])[name] = args[1];
                    return new EmptyCommand();
                }).Execute();
        }
    }
}
