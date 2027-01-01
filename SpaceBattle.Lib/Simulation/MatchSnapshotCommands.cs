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
        RestoreState();
        ResumeTimers();
    }

    internal void RestoreState()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Match '{_match.Id}' must be started before its snapshot can be restored.");
        if (_context.Rules.SnapshotInterval <= TimeSpan.Zero)
            throw new InvalidOperationException("Snapshot interval must be positive.");
        if (_context.Gameplay is not IMatchStateStore stateStore)
            throw new InvalidOperationException("Gameplay store does not support match snapshots.");
        if (_context is not IMatchSnapshotContext snapshotContext)
            throw new InvalidOperationException("Gameplay context does not provide match snapshots.");

        var state = snapshotContext.Snapshots.Get(_match.Id);

        try
        {
            _context.Gameplay.GetField(_match.Id);
        }
        catch (KeyNotFoundException)
        {
            _context.Gameplay.Prepare(_match, _context.Rules);
        }

        stateStore.Restore(_match.Id, state);
    }

    internal void ResumeTimers()
    {
        var state = ((IMatchSnapshotContext)_context).Snapshots.Get(_match.Id);
        GameplayTimerKeys.CancelAll(_context.Timer, _match.Id);

        var tick = _context.Factory.Create("Commands.TickCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Tick(_match.Id), _context.Rules.TickInterval, tick);

        var income = _context.Factory.Create("Commands.ProduceIncomeCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Income(_match.Id), _context.Rules.IncomeInterval, income);

        var expire = _context.Factory.Create("Commands.ExpireMatchTimeCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.MatchEnd(_match.Id), state.RemainingTime, expire);

        var save = _context.Factory.Create("Commands.SaveMatchSnapshotCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Snapshot(_match.Id), _context.Rules.SnapshotInterval, save);
    }
}
