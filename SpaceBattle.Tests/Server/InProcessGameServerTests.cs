using System.Text.Json;
using SpaceBattle.Lib;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Tests.Runtime;

namespace SpaceBattle.Tests.Server;

public class InProcessGameServerTests
{
    [Fact]
    public void Shutdown_drains_accepted_moves_on_worker_threads_and_releases_their_slots()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
        new RegisterIoCDependencyMovingObjectAdapter().Execute();
        new RegisterIoCDependencyMoveCommand().Execute();

        var objects = new GameObjectRepository();
        var ship = new Dictionary<string, object> { ["position"] = new Vector(0, 0), ["velocity"] = new Vector(2, -1) };
        objects.Set("s1", ship);
        var bindings = new Dictionary<string, Func<JsonElement, object[]>>
        {
            ["Move"] = msg => [objects.Get(msg.GetProperty("shipId").GetString()!)]
        };
        var handler = new RecordingErrorHandler();
        var executor = new CommandExecutor(handler);
        var a = new MatchWorker([], executor);
        var b = new MatchWorker([], executor);
        MatchSlot Slot(string id) => new(id, 1, TimeSpan.FromMilliseconds(5), TimeProvider.System, executor,
            inner => new ScopeCommand(scope, inner));

        using var server = new InProcessGameServer([new("A", 1, a), new("B", 1, b)],
            new IocCommandFactory(), bindings);
        Assert.Equal("A", server.OpenMatch(Slot("m1")));
        Assert.Equal("B", server.OpenMatch(Slot("m2")));
        Assert.Null(server.OpenMatch(Slot("extra")));
        Assert.True(server.CloseMatch("m2"));
        Assert.False(server.CloseMatch("m2"));
        for (var i = 0; i < 10; i++)
            Assert.Equal(RoutingResult.Forwarded,
                server.Receive("B", """{"command":"Move","matchId":"m1","shipId":"s1"}"""));

        server.Dispose();
        Assert.Equal(new Vector(20, -10), ship["position"]);
        Assert.Empty(handler.Errors);
        Assert.Equal(0, a.SlotCount + b.SlotCount);
        Assert.Throws<ObjectDisposedException>(() => server.OpenMatch(Slot("again")));
        Assert.Throws<ObjectDisposedException>(() => server.CloseMatch("m1"));
        Assert.Throws<ObjectDisposedException>(() => server.Receive("A", "{}"));
    }
}
