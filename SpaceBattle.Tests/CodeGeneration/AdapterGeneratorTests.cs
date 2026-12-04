using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using Ioc = App.Ioc;

namespace SpaceBattle.Tests.CodeGeneration;

public class AdapterGeneratorTests
{
    public interface ISample
    {
        string Name { get; set; }

        int Count { get; set; }

        string ReadOnly { get; }

        string Missing { get; }
    }

    public interface IWithMethod
    {
        void Do();
    }

    public AdapterGeneratorTests()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();

        RegisterGet(nameof(ISample.Name), item => item["name"]);
        RegisterSet(nameof(ISample.Name), (item, value) => item["name"] = value);
        RegisterGet(nameof(ISample.Count), item => item["count"]);
        RegisterSet(nameof(ISample.Count), (item, value) => item["count"] = value);
        RegisterGet(nameof(ISample.ReadOnly), _ => "fixed");
    }

    [Fact]
    public void Creates_type_implementing_interface()
    {
        var adapter = new AdapterGenerator().Create<ISample>(new Dictionary<string, object>());

        Assert.IsAssignableFrom<ISample>(adapter);
    }

    [Fact]
    public void Reads_and_writes_properties_through_bag()
    {
        var bag = new Dictionary<string, object>();
        var adapter = new AdapterGenerator().Create<ISample>(bag);

        adapter.Name = "alpha";
        adapter.Count = 7;

        Assert.Equal("alpha", bag["name"]);
        Assert.Equal(7, bag["count"]);
        Assert.Equal("alpha", adapter.Name);
        Assert.Equal(7, adapter.Count);
        Assert.Equal("fixed", adapter.ReadOnly);
    }

    [Fact]
    public void Missing_strategy_fails()
    {
        var adapter = new AdapterGenerator().Create<ISample>(new Dictionary<string, object>());

        Assert.ThrowsAny<Exception>(() => _ = adapter.Missing);
    }

    [Fact]
    public void Caches_type_per_interface()
    {
        var cache = new AdapterTypeCache();
        var generator = new AdapterGenerator(cache);

        var first = generator.GetOrCreate(typeof(ISample));
        var second = generator.GetOrCreate(typeof(ISample));

        Assert.Same(first, second);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void Rejects_interface_with_methods()
    {
        Assert.Throws<ArgumentException>(() => new AdapterGenerator().GetOrCreate(typeof(IWithMethod)));
    }

    private static string Key(string propertyName) => $"Properties.{typeof(ISample).FullName}.{propertyName}";

    private static void RegisterGet(string propertyName, Func<IDictionary<string, object>, object> get) =>
        Ioc.Resolve<App.ICommand>(
            "IoC.Register",
            Key(propertyName),
            (object[] args) => get((IDictionary<string, object>)args[0])).Execute();

    private static void RegisterSet(string propertyName, Action<IDictionary<string, object>, object> set) =>
        Ioc.Resolve<App.ICommand>(
            "IoC.Register",
            Key(propertyName) + ".Set",
            (object[] args) =>
            {
                set((IDictionary<string, object>)args[0], args[1]);
                return new EmptyCommand();
            }).Execute();
}
