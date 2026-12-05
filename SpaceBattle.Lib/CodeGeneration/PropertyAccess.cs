namespace SpaceBattle.Lib.CodeGeneration;

public static class PropertyAccess
{
    public static T Get<T>(object item, string key) => App.Ioc.Resolve<T>(key, item);

    public static void Set<T>(object item, string key, T value) =>
        App.Ioc.Resolve<App.ICommand>(key + ".Set", item, value).Execute();
}
