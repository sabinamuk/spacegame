using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Lib.Simulation;

public sealed class SaveMatchSnapshotCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public SaveMatchSnapshotCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;
        if (_context.Rules.SnapshotInterval <= TimeSpan.Zero)
            throw new InvalidOperationException("Snapshot interval must be positive.");
        if (_context.Gameplay is not IMatchStateStore stateStore)
            throw new InvalidOperationException("Gameplay store does not support match snapshots.");
        if (_context is not IMatchSnapshotContext snapshotContext)
            throw new InvalidOperationException("Gameplay context does not provide match snapshots.");

        var state = new MatchStateDto(
            stateStore.GetTick(_match.Id),
            _context.Gameplay.GetShips(_match.Id).Select(ship => new ShipStateDto(
                ship.Id, ship.OwnerId, ship.X, ship.Y, ship.Heading, ship.Hp, ship.Ammo, ship.Cooldown, ship.Destroyed)).ToArray(),
            _context.Gameplay.GetProjectiles(_match.Id).Select(projectile => new ProjectileStateDto(
                projectile.Id, projectile.OwnerId, projectile.X, projectile.Y, projectile.Dx, projectile.Dy,
                projectile.Damage, projectile.Ttl)).ToArray(),
            _context.Gameplay.GetTerritories(_match.Id).Select(territory => new TerritoryStateDto(
                territory.Id, territory.X, territory.Y, territory.OwnerId, territory.IncomeSources.ToArray())).ToArray(),
            _context.Gameplay.GetIncomeSources(_match.Id).Select(source => new IncomeSourceStateDto(
                source.Id, source.X, source.Y, source.OwnerId, source.Amount)).ToArray(),
            _context.Gameplay.GetAccounts(_match.Id).Select(account => new AccountStateDto(
                account.PlayerId, account.Balance.Amount, account.Eliminated, account.EliminationOrder, account.Elo)).ToArray(),
            _context.Timer.GetRemainingTime(GameplayTimerKeys.MatchEnd(_match.Id)));

        snapshotContext.Snapshots.Save(_match.Id, state);
        _context.Events.Publish(new MatchSnapshotSaved(_match.Id, state.Tick));

        var next = _context.Factory.Create("Commands.SaveMatchSnapshotCommand", _match, _context);
        _context.Timer.Schedule(
            GameplayTimerKeys.Snapshot(_match.Id),
            _context.Rules.SnapshotInterval,
            next);
    }
}

public sealed class RestoreMatchSnapshotCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public RestoreMatchSnapshotCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        MatchSnapshotRestoration.RestoreState(_match, _context);
        MatchSnapshotRestoration.ResumeTimers(_match, _context);
    }
}

internal static class MatchSnapshotRestoration
{
    internal static void RestoreState(IMatch match, IGameplayContext context)
    {
        if (match.State != MatchState.Started)
            throw new InvalidOperationException($"Match '{match.Id}' must be started before its snapshot can be restored.");
        if (context.Rules.SnapshotInterval <= TimeSpan.Zero)
            throw new InvalidOperationException("Snapshot interval must be positive.");
        if (context.Gameplay is not IMatchStateStore stateStore)
            throw new InvalidOperationException("Gameplay store does not support match snapshots.");
        if (context is not IMatchSnapshotContext snapshotContext)
            throw new InvalidOperationException("Gameplay context does not provide match snapshots.");

        var state = snapshotContext.Snapshots.Get(match.Id);

        try
        {
            context.Gameplay.GetField(match.Id);
        }
        catch (KeyNotFoundException)
        {
            context.Gameplay.Prepare(match, context.Rules);
        }

        stateStore.Restore(match.Id, state);
    }

    internal static void ResumeTimers(IMatch match, IGameplayContext context)
    {
        var state = ((IMatchSnapshotContext)context).Snapshots.Get(match.Id);
        GameplayTimerKeys.CancelAll(context.Timer, match.Id);

        var tick = context.Factory.Create("Commands.TickCommand", match, context);
        context.Timer.Schedule(GameplayTimerKeys.Tick(match.Id), context.Rules.TickInterval, tick);

        var income = context.Factory.Create("Commands.ProduceIncomeCommand", match, context);
        context.Timer.Schedule(GameplayTimerKeys.Income(match.Id), context.Rules.IncomeInterval, income);

        var expire = context.Factory.Create("Commands.ExpireMatchTimeCommand", match, context);
        context.Timer.Schedule(GameplayTimerKeys.MatchEnd(match.Id), state.RemainingTime, expire);

        var save = context.Factory.Create("Commands.SaveMatchSnapshotCommand", match, context);
        context.Timer.Schedule(GameplayTimerKeys.Snapshot(match.Id), context.Rules.SnapshotInterval, save);
    }
}
