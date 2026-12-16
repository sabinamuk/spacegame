using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Lib.Simulation;

public sealed class MatchStartedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public MatchStartedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var match = _context.Matches.GetMatch(domainEvent.MatchId);
        _context.Factory.Create("Commands.PrepareGameFieldCommand", match, _context).Execute();
    }
}

public sealed class FieldPreparedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public FieldPreparedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var match = _context.Matches.GetMatch(domainEvent.MatchId);
        var income = _context.Factory.Create("Commands.ProduceIncomeCommand", match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Income(domainEvent.MatchId), _context.Rules.IncomeInterval, income);

        var expire = _context.Factory.Create("Commands.ExpireMatchTimeCommand", match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.MatchEnd(domainEvent.MatchId), _context.Rules.MatchDuration, expire);
    }
}

public sealed class TerritoryCapturedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public TerritoryCapturedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var captured = (TerritoryCaptured)domainEvent;
        var match = _context.Matches.GetMatch(captured.MatchId);
        var territory = _context.Gameplay.GetTerritory(captured.MatchId, captured.TerritoryId);
        var account = _context.Gameplay.GetAccount(captured.MatchId, captured.PlayerId);

        foreach (var sourceId in territory.IncomeSources)
        {
            var source = _context.Gameplay.GetIncomeSource(captured.MatchId, sourceId);
            _context.Factory.Create("Commands.ChangeIncomeSourceOwnerCommand", match, source, account, _context).Execute();
        }
    }
}

public sealed class IncomeProducedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public IncomeProducedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var produced = (IncomeProduced)domainEvent;
        var match = _context.Matches.GetMatch(produced.MatchId);
        var account = _context.Gameplay.GetAccount(produced.MatchId, produced.OwnerId);
        var source = _context.Gameplay.GetIncomeSource(produced.MatchId, produced.SourceId);
        _context.Factory.Create("Commands.AccreditIncomeCommand", match, account, source, _context).Execute();
    }
}

public sealed class GameplayMatchCancelledHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public GameplayMatchCancelledHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        _context.Timer.Cancel(GameplayTimerKeys.Income(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.MatchEnd(domainEvent.MatchId));
    }
}
