using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Lib.Rating;

public interface IRatingContext
{
    IGameplayContext Game { get; }
    IEloCalculator Calculator { get; }
    IRatingStore Store { get; }
}

public sealed class RatingContext : IRatingContext
{
    public RatingContext(IGameplayContext game, IRatingStore store, IEloCalculator calculator)
    {
        Game = game ?? throw new ArgumentNullException(nameof(game));
        Store = store ?? throw new ArgumentNullException(nameof(store));
        Calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        var projection = new LeaderboardProjection(store);
        game.Events.Subscribe<ProfileCreated>(projection);
        game.Events.Subscribe<EloChanged>(projection);
        Leaderboard = projection;
    }

    public ILeaderboard Leaderboard { get; }
    public IGameplayContext Game { get; }
    public IRatingStore Store { get; }
    public IEloCalculator Calculator { get; }
}

public static class RatingModule
{
    public static RatingContext Attach(IGameplayContext game)
    {
        var context = new RatingContext(game, new InMemoryRatingStore(), new EloCalculator());
        new CommandRegistrationGenerator().Register(typeof(RatingModule).Assembly,
            type => type.Namespace == typeof(RatingModule).Namespace);

        game.Events.Subscribe<FieldPrepared>(new CreateProfilesHandler(context));
        game.Events.Subscribe<MatchFinished>(new SaveMatchResultHandler(context));
        game.Events.Subscribe<MatchResultSaved>(new RecalculateEloHandler(context));
        return context;
    }
}
