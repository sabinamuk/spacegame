using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Lib.Rating;

public sealed class CreateProfileCommand(IMatch match, IAccount account, IRatingContext context) : ICommand
{
    public void Execute()
    {
        var profile = new Profile(account.PlayerId, context.Game.Rules.StartingElo);
        if (context.Store.TryCreate(profile))
            context.Game.Events.Publish(new ProfileCreated(match.Id, profile));

        account.Elo = context.Store.GetProfile(account.PlayerId).Elo;
    }
}

public sealed class SaveMatchResultCommand(IMatchResult result, IRatingContext context) : ICommand
{
    public void Execute()
    {
        var match = context.Game.Matches.GetMatch(result.MatchId);
        if (match.State == MatchState.Finished && context.Store.TrySave(result))
            context.Game.Events.Publish(new MatchResultSaved(result.MatchId));
    }
}

public sealed class RecalculateEloCommand(IMatchResult result, IRatingContext context) : ICommand
{
    public void Execute()
    {
        var deltas = context.Calculator.Calculate(result);
        context.Game.Factory.Create("Commands.UpdateProfileEloCommand", result, deltas, context).Execute();
    }
}

public sealed class UpdateProfileEloCommand(
    IMatchResult result, IReadOnlyDictionary<string, int> deltas, IRatingContext context) : ICommand
{
    public void Execute()
    {
        foreach (var change in context.Store.Apply(result, deltas))
            context.Game.Events.Publish(change);
    }
}
