using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Tests.Runtime;

namespace SpaceBattle.Tests.Matches;

public class MatchAllocatorTests
{
    [Fact]
    public void Allocates_and_releases_through_server_pool()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
        MatchAdapters.RegisterPropertyStrategies();

        var executor = new CommandExecutor(new RecordingErrorHandler());
        var worker = new MatchWorker(Array.Empty<MatchSlot>(), executor, 8);
        var pool = new ServerPool(new[] { new ServerNode("A", 1, worker) });
        var allocator = new ServerPoolMatchAllocator(
            pool,
            match => new MatchSlot(match.Id, 8, TimeSpan.FromSeconds(1), TimeProvider.System, executor));

        var first = MatchFactory.Create("m1", "p1", "p2");
        var second = MatchFactory.Create("m2", "p1", "p2");

        Assert.Equal("A", allocator.Allocate(first));
        Assert.Null(allocator.Allocate(second));

        allocator.Release("m1");

        Assert.Equal("A", allocator.Allocate(second));
    }
}
