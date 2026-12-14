using System.Text.Json;
using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;
using SpaceBattle.Tests.Runtime;

namespace SpaceBattle.Tests.Matches;

public class MatchEndpointTests
{
    [Fact]
    public void Json_commands_drive_match_through_worker_quantum()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();

        new CommandRegistrationGenerator().Register(
            typeof(CreateMatchCommand).Assembly,
            type => type.Namespace == "SpaceBattle.Lib.Matches" && type.Name.EndsWith("Command", StringComparison.Ordinal));

        var executor = new CommandExecutor(new RecordingErrorHandler());
        var slot = new MatchSlot("duel", 8, TimeSpan.FromSeconds(1), TimeProvider.System, executor,
            command => new ScopeCommand(scope, command));
        var worker = new MatchWorker(Array.Empty<MatchSlot>(), executor, 16);
        var pool = new ServerPool(new[] { new ServerNode("A", 1, worker) });
        Assert.Equal("A", pool.TryAllocate(slot));

        var store = new InMemoryMatchStore();
        var scheduler = new VirtualScheduler();
        var bus = new EventBus();
        var factory = new IocCommandFactory();
        var context = new MatchContext(store, new MatchTimer(scheduler), new FakeAllocator(), bus, factory, GameRules.Default);
        MatchFeature.Attach(context, bus);

        var match = MatchFactory.Create("duel", "p1", "p2");
        var bindings = new Dictionary<string, Func<JsonElement, object[]>>
        {
            ["CreateMatchCommand"] = _ => new object[] { match, context },
            ["AcceptMatchCommand"] = message =>
            {
                var matchId = message.GetProperty("matchId").GetString()!;
                var playerId = message.GetProperty("playerId").GetString()!;
                return new object[] { store.GetMatch(matchId), store.GetPlayer(matchId, playerId), context };
            }
        };
        var endpoint = new Endpoint(factory, new MessageRouter("A", pool, new InProcessTransport(pool)), bindings);

        Assert.Equal(RoutingResult.Accepted, endpoint.Receive("""{"command":"CreateMatchCommand","matchId":"duel"}"""));
        worker.Drain();
        Assert.Equal(MatchState.ConsentRequested, match.State);

        Assert.Equal(RoutingResult.Accepted, endpoint.Receive("""{"command":"AcceptMatchCommand","matchId":"duel","playerId":"p1"}"""));
        worker.Drain();
        Assert.Equal(MatchState.ConsentRequested, match.State);

        Assert.Equal(RoutingResult.Accepted, endpoint.Receive("""{"command":"AcceptMatchCommand","matchId":"duel","playerId":"p2"}"""));
        worker.Drain();

        Assert.Equal(MatchState.Started, match.State);
        Assert.Equal("server-1", match.ServerId);
        Assert.Equal(MatchState.Started, store.GetStatus("duel").State);
        Assert.Equal(2, store.GetStatus("duel").AcceptedCount);
    }
}
