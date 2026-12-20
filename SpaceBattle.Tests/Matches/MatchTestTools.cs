using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Tests.Matches;

public sealed class FakeAllocator : IMatchServerAllocator
{
    public string? ServerId { get; set; } = "server-1";

    public int Allocations { get; private set; }

    public List<string> Released { get; } = new();

    public string? Allocate(IMatch match)
    {
        Allocations++;
        return ServerId;
    }

    public void Release(string matchId) => Released.Add(matchId);
}

public static class MatchFactory
{
    public static IMatch Create(string matchId, params string[] players)
    {
        var bag = new Dictionary<string, object>
        {
            [nameof(IMatch.Id)] = matchId,
            [nameof(IMatch.State)] = MatchState.Created,
            [nameof(IMatch.Players)] = players,
            [nameof(IMatch.ServerId)] = string.Empty,
            [nameof(IMatch.CancellationReason)] = string.Empty
        };

        return new AdapterGenerator().Create<IMatch>(bag);
    }

    public static IMatchPlayer Player(string playerId)
    {
        var bag = new Dictionary<string, object>
        {
            [nameof(IMatchPlayer.PlayerId)] = playerId,
            [nameof(IMatchPlayer.Accepted)] = false
        };

        return new AdapterGenerator().Create<IMatchPlayer>(bag);
    }
}

public sealed class MatchFeature
{
    public MatchFeature()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = App.Ioc.Resolve<object>("IoC.Scope.Create");
        App.Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();

        new CommandRegistrationGenerator().Register(
            typeof(CreateMatchCommand).Assembly,
            type => type.Namespace == "SpaceBattle.Lib.Matches" && type.Name.EndsWith("Command", StringComparison.Ordinal));

        Store = new InMemoryMatchStore();
        Scheduler = new VirtualScheduler();
        Timer = new MatchTimer(Scheduler);
        Allocator = new FakeAllocator();
        Bus = new EventBus();
        Commands = new IocCommandFactory();
        Context = new MatchContext(Store, Timer, Allocator, Bus, Commands, GameRules.Default);
        Attach(Context, Bus);
    }

    public static void Attach(IMatchContext context, IEventBus bus)
    {
        bus.Subscribe<MatchCreated>(new MatchCreatedHandler(context));
        bus.Subscribe<PlayerAcceptedMatch>(new PlayerAcceptedHandler(context));
        bus.Subscribe<PlayersReady>(new PlayersReadyHandler(context));
        bus.Subscribe<ServerAllocated>(new ServerAllocatedHandler(context));
        bus.Subscribe<ConsentTimedOut>(new ConsentTimedOutHandler(context));
        bus.Subscribe<MatchCancelled>(new MatchCancelledHandler(context));

        var projection = new MatchStatusProjection(context);
        bus.Subscribe<MatchCreated>(projection);
        bus.Subscribe<MatchConsentRequested>(projection);
        bus.Subscribe<PlayerAcceptedMatch>(projection);
        bus.Subscribe<PlayersReady>(projection);
        bus.Subscribe<ServerAllocated>(projection);
        bus.Subscribe<MatchServerChanged>(projection);
        bus.Subscribe<MatchStarted>(projection);
        bus.Subscribe<MatchCancelled>(projection);
        bus.Subscribe<ConsentTimedOut>(projection);
        bus.Subscribe<MatchFinished>(projection);
        bus.Subscribe<MatchAborted>(projection);
    }

    public InMemoryMatchStore Store { get; }

    public VirtualScheduler Scheduler { get; }

    public MatchTimer Timer { get; }

    public FakeAllocator Allocator { get; }

    public EventBus Bus { get; }

    public IocCommandFactory Commands { get; }

    public IMatchContext Context { get; }

    public IMatch CreateMatch(string matchId, params string[] players)
    {
        var match = MatchFactory.Create(matchId, players);
        Commands.Create("Commands.CreateMatchCommand", match, Context).Execute();
        return match;
    }

    public void Accept(IMatch match, string playerId) =>
        Commands.Create("Commands.AcceptMatchCommand", match, Store.GetPlayer(match.Id, playerId), Context).Execute();
}
