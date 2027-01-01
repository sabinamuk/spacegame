using SpaceBattle.Lib;
using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Server;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Tests.Matches;

namespace SpaceBattle.Tests.Simulation;

public sealed class GameplayFeature
{
    public GameplayFeature(GameRules? rules = null)
    {
        Rules = rules ?? GameRules.Default;
        Match = new MatchFeature();
        Gameplay = new InMemoryGameplayStore();
        Snapshots = new InMemoryMatchSnapshot();
        Context = new GameplayContext(
            Gameplay,
            Match.Store,
            Match.Timer,
            Match.Bus,
            Match.Commands,
            Rules,
            Snapshots);

        new CommandRegistrationGenerator().Register(
            typeof(PrepareGameFieldCommand).Assembly,
            type => type.Namespace == "SpaceBattle.Lib.Simulation" && type.Name.EndsWith("Command", StringComparison.Ordinal));

        MigrationModule.Register();

        Bus.Subscribe<MatchStarted>(new MatchStartedHandler(Context));
        Bus.Subscribe<FieldPrepared>(new FieldPreparedHandler(Context));
        Bus.Subscribe<TerritoryCaptured>(new TerritoryCapturedHandler(Context));
        Bus.Subscribe<TerritoryLost>(new TerritoryLostHandler(Context));
        Bus.Subscribe<IncomeProduced>(new IncomeProducedHandler(Context));
        Bus.Subscribe<MatchCancelled>(new GameplayMatchCancelledHandler(Context));
        Bus.Subscribe<FundsWithdrawn>(new FundsWithdrawnHandler(Context));
        Bus.Subscribe<ProjectileHit>(new ProjectileHitHandler(Context));
        Bus.Subscribe<ShipsCollided>(new ShipsCollidedHandler(Context));
        Bus.Subscribe<DamageApplied>(new DamageAppliedHandler(Context));
        Bus.Subscribe<PlayerEliminated>(new PlayerEliminatedHandler(Context));
        Bus.Subscribe<MatchTimeExpired>(new MatchTimeExpiredHandler(Context));
        Bus.Subscribe<MatchFinished>(new MatchFinishedHandler(Context));
        Bus.Subscribe<MatchAborted>(new MatchAbortedHandler(Context));
    }

    public GameRules Rules { get; }

    public MatchFeature Match { get; }

    public InMemoryGameplayStore Gameplay { get; }

    public InMemoryMatchSnapshot Snapshots { get; }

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
