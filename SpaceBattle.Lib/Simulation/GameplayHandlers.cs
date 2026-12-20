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

        var tick = _context.Factory.Create("Commands.TickCommand", match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Tick(domainEvent.MatchId), _context.Rules.TickInterval, tick);

        var expire = _context.Factory.Create("Commands.ExpireMatchTimeCommand", match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.MatchEnd(domainEvent.MatchId), _context.Rules.MatchDuration, expire);

        var snapshot = _context.Factory.Create("Commands.SaveMatchSnapshotCommand", match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Snapshot(domainEvent.MatchId), _context.Rules.SnapshotInterval, snapshot);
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

public sealed class TerritoryLostHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public TerritoryLostHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var lost = (TerritoryLost)domainEvent;
        var owner = _context.Gameplay.GetAccount(lost.MatchId, lost.PreviousOwnerId);

        if (owner.Eliminated)
            return;

        if (_context.Gameplay.GetTerritories(lost.MatchId).Any(territory => territory.OwnerId == lost.PreviousOwnerId))
            return;

        var match = _context.Matches.GetMatch(lost.MatchId);
        _context.Factory.Create("Commands.EliminatePlayerCommand", match, owner, _context).Execute();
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
        _context.Timer.Cancel(GameplayTimerKeys.Tick(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.MatchEnd(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.Snapshot(domainEvent.MatchId));
    }
}

public sealed class FundsWithdrawnHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public FundsWithdrawnHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var withdrawn = (FundsWithdrawn)domainEvent;
        var match = _context.Matches.GetMatch(withdrawn.MatchId);
        var account = _context.Gameplay.GetAccount(withdrawn.MatchId, withdrawn.PlayerId);
        _context.Factory.Create("Commands.SpawnShipCommand", match, account, _context).Execute();
    }
}

public sealed class ProjectileHitHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public ProjectileHitHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var hit = (ProjectileHit)domainEvent;
        var match = _context.Matches.GetMatch(hit.MatchId);
        var ship = _context.Gameplay.GetShip(hit.MatchId, hit.ShipId);
        var damage = new Damage(_context.Rules.ProjectileDamage);
        _context.Factory.Create("Commands.ApplyDamageCommand", match, ship, damage, _context).Execute();
    }
}

public sealed class ShipsCollidedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public ShipsCollidedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var collision = (ShipsCollided)domainEvent;
        var match = _context.Matches.GetMatch(collision.MatchId);
        var first = _context.Gameplay.GetShip(collision.MatchId, collision.FirstShipId);
        var second = _context.Gameplay.GetShip(collision.MatchId, collision.SecondShipId);
        var damage = new Damage(_context.Rules.CollisionDamage);
        _context.Factory.Create("Commands.ApplyDamageCommand", match, first, damage, _context).Execute();
        _context.Factory.Create("Commands.ApplyDamageCommand", match, second, damage, _context).Execute();
    }
}

public sealed class DamageAppliedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public DamageAppliedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var applied = (DamageApplied)domainEvent;
        var ship = _context.Gameplay.GetShip(applied.MatchId, applied.ShipId);

        if (ship.Hp > 0)
            return;

        var match = _context.Matches.GetMatch(applied.MatchId);
        _context.Factory.Create("Commands.DestroyShipCommand", match, ship, _context).Execute();
    }
}

public sealed class PlayerEliminatedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public PlayerEliminatedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var eliminated = (PlayerEliminated)domainEvent;
        var alive = _context.Gameplay.GetAccounts(eliminated.MatchId).Count(account => !account.Eliminated);

        if (alive > 1)
            return;

        var match = _context.Matches.GetMatch(eliminated.MatchId);
        _context.Factory.Create("Commands.FinishMatchCommand", match, _context).Execute();
    }
}

public sealed class MatchTimeExpiredHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public MatchTimeExpiredHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var match = _context.Matches.GetMatch(domainEvent.MatchId);
        _context.Factory.Create("Commands.FinishMatchCommand", match, _context).Execute();
    }
}

public sealed class MatchFinishedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public MatchFinishedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        _context.Timer.Cancel(GameplayTimerKeys.Income(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.Tick(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.MatchEnd(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.Snapshot(domainEvent.MatchId));
    }
}

public sealed class MatchAbortedHandler : IEventHandler
{
    private readonly IGameplayContext _context;

    public MatchAbortedHandler(IGameplayContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        _context.Timer.Cancel(GameplayTimerKeys.Income(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.Tick(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.MatchEnd(domainEvent.MatchId));
        _context.Timer.Cancel(GameplayTimerKeys.Snapshot(domainEvent.MatchId));
    }
}
