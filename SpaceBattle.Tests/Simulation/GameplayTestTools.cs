using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Tests.Matches;

namespace SpaceBattle.Tests.Simulation;

public sealed class GameplayFeature
{
    public GameplayFeature()
    {
        Match = new MatchFeature();
        Gameplay = new InMemoryGameplayStore();
        Context = new GameplayContext(
            Gameplay,
            Match.Store,
            Match.Timer,
            Match.Bus,
            Match.Commands,
            GameRules.Default);

        new CommandRegistrationGenerator().Register(
            typeof(PrepareGameFieldCommand).Assembly,
            type => type.Namespace == "SpaceBattle.Lib.Simulation" && type.Name.EndsWith("Command", StringComparison.Ordinal));

        Bus.Subscribe<MatchStarted>(new MatchStartedHandler(Context));
        Bus.Subscribe<FieldPrepared>(new FieldPreparedHandler(Context));
        Bus.Subscribe<TerritoryCaptured>(new TerritoryCapturedHandler(Context));
        Bus.Subscribe<IncomeProduced>(new IncomeProducedHandler(Context));
        Bus.Subscribe<MatchCancelled>(new GameplayMatchCancelledHandler(Context));
    }

    public MatchFeature Match { get; }

    public InMemoryGameplayStore Gameplay { get; }

    public IGameplayContext Context { get; }

    public IEventBus Bus => Match.Bus;

    public IMatch StartMatch(string matchId, params string[] players)
    {
        var match = Match.CreateMatch(matchId, players);

        foreach (var player in players)
            Match.Accept(match, player);

        return match;
    }
}
