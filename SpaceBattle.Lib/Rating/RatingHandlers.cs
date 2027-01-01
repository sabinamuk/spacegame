using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Lib.Rating;

public sealed class CreateProfilesHandler(IRatingContext context) : IEventHandler
{
    public void Handle(IEvent domainEvent)
    {
        var game = context.Game;
        var match = game.Matches.GetMatch(domainEvent.MatchId);
        foreach (var account in game.Gameplay.GetAccounts(match.Id))
            game.Factory.Create("Commands.CreateProfileCommand", match, account, context).Execute();
    }
}

public sealed class SaveMatchResultHandler(IRatingContext context) : IEventHandler
{
    public void Handle(IEvent domainEvent)
    {
        var finished = (MatchFinished)domainEvent;
        var game = context.Game;
        var match = game.Matches.GetMatch(finished.MatchId);
        if (match.State != MatchState.Finished)
            return;

        var standings = finished.Standings ?? MatchStandings.Calculate(match.Id, game.Gameplay);
        game.Factory.Create("Commands.SaveMatchResultCommand", new MatchResult(match.Id, standings), context).Execute();
    }
}

public sealed class RecalculateEloHandler(IRatingContext context) : IEventHandler
{
    public void Handle(IEvent domainEvent)
    {
        var result = context.Store.FindResult(domainEvent.MatchId);
        if (result != null)
            context.Game.Factory.Create("Commands.RecalculateEloCommand", result, context).Execute();
    }
}
