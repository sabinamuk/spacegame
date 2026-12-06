using System.Text.Json;
using Moq;
using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Tests.Runtime;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Server;

public class ServerRoutingTests
{
    private readonly CommandExecutor _executor = new(new RecordingErrorHandler());

    private MatchWorker Worker(int capacity = 8) => new([], _executor, capacity);

    private MatchSlot Slot(string id, int capacity = 1, Func<ICommand, ICommand>? scope = null) =>
        new(id, capacity, TimeSpan.FromSeconds(1), TimeProvider.System, _executor, scope);

    [Theory]
    [InlineData("A", RoutingResult.Accepted)]
    [InlineData("B", RoutingResult.Forwarded)]
    public void Json_to_real_move_command_runs_only_inside_match_quantum(string ingress, RoutingResult expected)
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();
        new CommandRegistrationGenerator().Register(typeof(MoveCommand).Assembly, t => t == typeof(MoveCommand));

        var ship = new Mock<IMovable>();
        ship.SetupProperty(s => s.Position, new Vector(1, 2));
        ship.SetupGet(s => s.Velocity).Returns(new Vector(2, 3));
        var worker = Worker();
        var pool = new ServerPool([new("A", 1, worker), new("B", 1, Worker())]);
        Assert.Equal("A", pool.TryAllocate(Slot(new MatchId("duel").ToString(), scope: c => new ScopeCommand(scope, c))));
        var shipId = new ShipId("s1");
        var bindings = new Dictionary<string, Func<JsonElement, object[]>>
        {
            ["MoveCommand"] = msg => msg.GetProperty("shipId").GetString() == shipId.ToString()
                ? [ship.Object] : throw new JsonException("Unknown ship.")
        };
        IEndpoint endpoint = new Endpoint(new IocCommandFactory(),
            new MessageRouter(ingress, pool, new InProcessTransport(pool)), bindings);

        var result = endpoint.Receive("""{"command":"MoveCommand","matchId":"duel","shipId":"s1"}""");
        Assert.Equal(expected, result);
        Assert.Equal(new Vector(1, 2), ship.Object.Position);
        worker.Drain();
        Assert.Equal(new Vector(3, 5), ship.Object.Position);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"command":5,"matchId":"m"}""")]
    [InlineData("""{"command":"Move","matchId":"  "}""")]
    [InlineData("""{"command":"Move","matchId":"m","matchId":"n"}""")]
    [InlineData("""{"command":"Unregistered","matchId":"m"}""")]
    public void Invalid_json_or_unknown_operation_never_reaches_factory(string json)
    {
        var factory = new Mock<ICommandFactory>(MockBehavior.Strict);
        var pool = new ServerPool([new("A", 1, Worker())]);
        var endpoint = new Endpoint(factory.Object, new MessageRouter("A", pool, new InProcessTransport(pool)),
            new Dictionary<string, Func<JsonElement, object[]>>());
        Assert.ThrowsAny<JsonException>(() => endpoint.Receive(json));
        factory.VerifyNoOtherCalls();
    }

    [Fact]
    public void Both_routes_preserve_backpressure_and_unknown_match_status()
    {
        var worker = Worker(1);
        var pool = new ServerPool([new("A", 2, worker), new("B", 1, Worker())]);
        pool.TryAllocate(Slot("m"));
        var transport = new InProcessTransport(pool);
        var local = new MessageRouter("A", pool, transport);
        var remote = new MessageRouter("B", pool, transport);
        var command = new EmptyCommand();
        Assert.Equal(RoutingResult.MatchNotFound, remote.Route("missing", command));
        Assert.Equal(RoutingResult.MatchNotFound, transport.Send("B", "m", command));
        Assert.Equal(RoutingResult.Forwarded, remote.Route("m", command));
        Assert.Equal(RoutingResult.QueueFull, remote.Route("m", command));
        Assert.Equal(RoutingResult.QueueFull, local.Route("m", command));
        worker.Drain();
        Assert.Equal(RoutingResult.Accepted, local.Route("m", command));
    }

    [Fact]
    public void Releasing_then_reusing_an_id_preserves_the_scope_of_accepted_work()
    {
        var log = new List<string>();
        MatchSlot Scoped(string name) => Slot("same", scope: inner => new ActionCommand(() =>
        {
            log.Add(name);
            inner.Execute();
        }));
        var worker = Worker();
        var pool = new ServerPool([new("A", 1, worker)]);
        var router = new MessageRouter("A", pool, new InProcessTransport(pool));
        pool.TryAllocate(Scoped("old"));
        router.Route("same", new ActionCommand(() => log.Add("one")));
        Assert.True(pool.Release("same"));
        Assert.Equal(RoutingResult.MatchNotFound, router.Route("same", new EmptyCommand()));
        pool.TryAllocate(Scoped("new"));
        router.Route("same", new ActionCommand(() => log.Add("two")));
        worker.Drain();
        Assert.Equal(new[] { "old", "one", "new", "two" }, log);
    }
}
