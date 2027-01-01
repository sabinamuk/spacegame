using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Lib.Simulation;

public sealed class PrepareGameFieldCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public PrepareGameFieldCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Field can only be prepared for a started match, got {_match.State}.");

        _context.Gameplay.Prepare(_match, _context.Rules);
        _context.Events.Publish(new FieldPrepared(_match.Id));
    }
}

public sealed class CaptureTerritoryCommand : ICommand
{
    private readonly IMatch _match;
    private readonly ITerritory _territory;
    private readonly IAccount _account;
    private readonly IGameplayContext _context;

    public CaptureTerritoryCommand(IMatch match, ITerritory territory, IAccount account, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _territory = territory ?? throw new ArgumentNullException(nameof(territory));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Territory can only be captured in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetAccount(_match.Id, _account.PlayerId), _account))
            throw new InvalidOperationException($"Account '{_account.PlayerId}' does not belong to match '{_match.Id}'.");

        if (!ReferenceEquals(_context.Gameplay.GetTerritory(_match.Id, _territory.Id), _territory))
            throw new InvalidOperationException($"Territory '{_territory.Id}' does not belong to match '{_match.Id}'.");

        if (_territory.OwnerId == _account.PlayerId)
            return;

        var ships = _context.Gameplay.GetShips(_match.Id)
            .Where(ship => !ship.Destroyed && ship.X == _territory.X && ship.Y == _territory.Y)
            .ToList();

        if (ships.Count == 0)
            return;

        var counts = ships
            .GroupBy(ship => ship.OwnerId)
            .Select(group => new { OwnerId = group.Key, Count = group.Count() })
            .OrderByDescending(entry => entry.Count)
            .ThenBy(entry => entry.OwnerId, StringComparer.Ordinal)
            .ToList();

        if (counts.Count > 1 && counts[0].Count == counts[1].Count)
            return;

        if (counts[0].OwnerId != _account.PlayerId)
            return;

        var previousOwner = _territory.OwnerId;
        _territory.OwnerId = _account.PlayerId;
        _context.Events.Publish(new TerritoryCaptured(_match.Id, _territory.Id, _account.PlayerId));

        if (previousOwner.Length > 0)
            _context.Events.Publish(new TerritoryLost(_match.Id, _territory.Id, previousOwner));
    }
}

public sealed class ChangeIncomeSourceOwnerCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IIncomeSource _source;
    private readonly IAccount _account;
    private readonly IGameplayContext _context;

    public ChangeIncomeSourceOwnerCommand(
        IMatch match,
        IIncomeSource source,
        IAccount account,
        IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Income source can only change owner in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetAccount(_match.Id, _account.PlayerId), _account))
            throw new InvalidOperationException($"Account '{_account.PlayerId}' does not belong to match '{_match.Id}'.");

        if (!ReferenceEquals(_context.Gameplay.GetIncomeSource(_match.Id, _source.Id), _source))
            throw new InvalidOperationException($"Income source '{_source.Id}' does not belong to match '{_match.Id}'.");

        _source.OwnerId = _account.PlayerId;
        _context.Events.Publish(new IncomeSourceOwnerChanged(_match.Id, _source.Id, _account.PlayerId));
    }
}

public sealed class ProduceIncomeCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public ProduceIncomeCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;

        foreach (var source in _context.Gameplay.GetIncomeSources(_match.Id))
        {
            _context.Events.Publish(new IncomeProduced(_match.Id, source.Id, source.OwnerId, source.Amount));
        }

        var next = _context.Factory.Create("Commands.ProduceIncomeCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Income(_match.Id), _context.Rules.IncomeInterval, next);
    }
}

public sealed class AccreditIncomeCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IAccount _account;
    private readonly IIncomeSource _source;
    private readonly IGameplayContext _context;

    public AccreditIncomeCommand(IMatch match, IAccount account, IIncomeSource source, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;

        _account.Balance = _account.Balance + new Money(_source.Amount);
        _context.Events.Publish(new IncomeAccredited(_match.Id, _account.PlayerId, _source.Amount));
    }
}

public sealed class ExpireMatchTimeCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public ExpireMatchTimeCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;

        _context.Events.Publish(new MatchTimeExpired(_match.Id));
    }
}

public sealed class BuyShipCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IAccount _account;
    private readonly IGameplayContext _context;

    public BuyShipCommand(IMatch match, IAccount account, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Ships can only be bought in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetAccount(_match.Id, _account.PlayerId), _account))
            throw new InvalidOperationException($"Account '{_account.PlayerId}' does not belong to match '{_match.Id}'.");

        var price = new Money(_context.Rules.ShipPrice);

        if (_account.Balance < price)
        {
            _context.Events.Publish(new PurchaseRejected(_match.Id, _account.PlayerId, "Not enough funds"));
            return;
        }

        _account.Balance = _account.Balance - price;
        _context.Events.Publish(new FundsWithdrawn(_match.Id, _account.PlayerId, price.Amount));
    }
}

public sealed class SpawnShipCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IAccount _account;
    private readonly IGameplayContext _context;

    public SpawnShipCommand(IMatch match, IAccount account, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Ships can only spawn in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetAccount(_match.Id, _account.PlayerId), _account))
            throw new InvalidOperationException($"Account '{_account.PlayerId}' does not belong to match '{_match.Id}'.");

        var home = _context.Gameplay.GetTerritories(_match.Id)
            .FirstOrDefault(territory => territory.OwnerId == _account.PlayerId)
            ?? throw new InvalidOperationException($"Player '{_account.PlayerId}' has no territory to spawn a ship.");

        var ship = _context.Gameplay.CreateShip(_match.Id, _account.PlayerId, home.X, home.Y, 0, _context.Rules);
        _context.Events.Publish(new ShipSpawned(_match.Id, ship.Id, ship.OwnerId, ship.X, ship.Y, ship.Heading));
    }
}

public sealed class TurnShipCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IShip _ship;
    private readonly IHeading _heading;
    private readonly IGameplayContext _context;

    public TurnShipCommand(IMatch match, IShip ship, IHeading heading, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _ship = ship ?? throw new ArgumentNullException(nameof(ship));
        _heading = heading ?? throw new ArgumentNullException(nameof(heading));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Ships can only turn in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetShip(_match.Id, _ship.Id), _ship))
            throw new InvalidOperationException($"Ship '{_ship.Id}' does not belong to match '{_match.Id}'.");

        if (_ship.Destroyed)
            return;

        _ship.Heading = _heading.Value;
        _context.Events.Publish(new ShipTurned(_match.Id, _ship.Id, _ship.Heading));
    }
}

public sealed class FireCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IShip _ship;
    private readonly IGameplayContext _context;

    public FireCommand(IMatch match, IShip ship, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _ship = ship ?? throw new ArgumentNullException(nameof(ship));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Ships can only fire in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetShip(_match.Id, _ship.Id), _ship))
            throw new InvalidOperationException($"Ship '{_ship.Id}' does not belong to match '{_match.Id}'.");

        if (_ship.Destroyed)
        {
            Reject("Ship is destroyed");
            return;
        }

        if (_ship.Ammo <= 0)
        {
            Reject("No ammo");
            return;
        }

        if (_ship.Cooldown > 0)
        {
            Reject("Weapon is cooling down");
            return;
        }

        var (dx, dy) = new Heading(_ship.Heading).ToVector();
        var speed = _context.Rules.ProjectileSpeed;
        var projectile = _context.Gameplay.CreateProjectile(
            _match.Id,
            _ship.OwnerId,
            _ship.X,
            _ship.Y,
            dx * speed,
            dy * speed,
            _context.Rules.ProjectileDamage,
            _context.Rules.ProjectileLifetimeTicks);

        _ship.Ammo -= 1;
        _ship.Cooldown = _context.Rules.CooldownTicks;
        _context.Events.Publish(new ShotFired(_match.Id, _ship.Id, projectile.Id, dx * speed, dy * speed));
    }

    private void Reject(string reason) => _context.Events.Publish(new ShotRejected(_match.Id, _ship.Id, reason));
}

public sealed class TickCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public TickCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;

        if (_context.Gameplay is not IMatchStateStore stateStore)
            throw new InvalidOperationException("Gameplay store does not support match ticks.");

        MoveShips();
        MoveProjectiles();
        DecrementCooldowns();
        stateStore.IncrementTick(_match.Id);

        var next = _context.Factory.Create("Commands.TickCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Tick(_match.Id), _context.Rules.TickInterval, next);
    }

    private void MoveShips()
    {
        var field = _context.Gameplay.GetField(_match.Id);
        var ships = _context.Gameplay.GetShips(_match.Id);
        var collidedPairs = new HashSet<string>(StringComparer.Ordinal);

        foreach (var ship in ships.Where(candidate => !candidate.Destroyed).ToList())
        {
            var (dx, dy) = new Heading(ship.Heading).ToVector();
            var targetX = ship.X + dx * _context.Rules.ShipSpeed;
            var targetY = ship.Y + dy * _context.Rules.ShipSpeed;
            var clampedX = Math.Clamp(targetX, 0, field.Width - 1);
            var clampedY = Math.Clamp(targetY, 0, field.Height - 1);

            if (clampedX != targetX || clampedY != targetY)
                _context.Events.Publish(new ShipReachedBorder(_match.Id, ship.Id, clampedX, clampedY));

            var shipsOnTarget = ships
                .Where(other => !other.Destroyed && other.Id != ship.Id && other.X == clampedX && other.Y == clampedY)
                .ToList();
            var foreign = shipsOnTarget.Where(other => other.OwnerId != ship.OwnerId).ToList();

            if (foreign.Count > 0)
            {
                foreach (var other in foreign)
                {
                    var pair = string.CompareOrdinal(ship.Id, other.Id) < 0
                        ? $"{ship.Id}|{other.Id}"
                        : $"{other.Id}|{ship.Id}";

                    if (collidedPairs.Add(pair))
                        _context.Events.Publish(new ShipsCollided(_match.Id, ship.Id, other.Id));
                }

                continue;
            }

            if (shipsOnTarget.Any(other => other.OwnerId == ship.OwnerId))
                continue;

            ship.X = clampedX;
            ship.Y = clampedY;
            _context.Events.Publish(new ShipMoved(_match.Id, ship.Id, ship.X, ship.Y));
        }
    }

    private void MoveProjectiles()
    {
        var field = _context.Gameplay.GetField(_match.Id);
        var ships = _context.Gameplay.GetShips(_match.Id);

        foreach (var projectile in _context.Gameplay.GetProjectiles(_match.Id))
        {
            projectile.X += projectile.Dx;
            projectile.Y += projectile.Dy;
            projectile.Ttl -= 1;

            if (projectile.X < 0 || projectile.X >= field.Width || projectile.Y < 0 || projectile.Y >= field.Height || projectile.Ttl <= 0)
            {
                _context.Gameplay.RemoveProjectile(_match.Id, projectile.Id);
                _context.Events.Publish(new ProjectileExpired(_match.Id, projectile.Id));
                continue;
            }

            _context.Events.Publish(new ProjectileMoved(_match.Id, projectile.Id, projectile.X, projectile.Y));

            var target = ships.FirstOrDefault(ship =>
                !ship.Destroyed &&
                ship.OwnerId != projectile.OwnerId &&
                ship.X == projectile.X &&
                ship.Y == projectile.Y);

            if (target is not null)
            {
                _context.Gameplay.RemoveProjectile(_match.Id, projectile.Id);
                _context.Events.Publish(new ProjectileHit(_match.Id, projectile.Id, target.Id));
            }
        }
    }

    private void DecrementCooldowns()
    {
        foreach (var ship in _context.Gameplay.GetShips(_match.Id))
        {
            if (!ship.Destroyed && ship.Cooldown > 0)
                ship.Cooldown -= 1;
        }
    }
}

public sealed class ApplyDamageCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IShip _ship;
    private readonly IDamage _damage;
    private readonly IGameplayContext _context;

    public ApplyDamageCommand(IMatch match, IShip ship, IDamage damage, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _ship = ship ?? throw new ArgumentNullException(nameof(ship));
        _damage = damage ?? throw new ArgumentNullException(nameof(damage));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Damage can only be applied in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetShip(_match.Id, _ship.Id), _ship))
            throw new InvalidOperationException($"Ship '{_ship.Id}' does not belong to match '{_match.Id}'.");

        if (_ship.Destroyed)
            return;

        _ship.Hp = Math.Max(0, _ship.Hp - _damage.Amount);
        _context.Events.Publish(new DamageApplied(_match.Id, _ship.Id, _damage.Amount));
    }
}

public sealed class DestroyShipCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IShip _ship;
    private readonly IGameplayContext _context;

    public DestroyShipCommand(IMatch match, IShip ship, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _ship = ship ?? throw new ArgumentNullException(nameof(ship));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Ships can only be destroyed in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetShip(_match.Id, _ship.Id), _ship))
            throw new InvalidOperationException($"Ship '{_ship.Id}' does not belong to match '{_match.Id}'.");

        if (_ship.Destroyed)
            return;

        _ship.Destroyed = true;
        _context.Gameplay.RemoveShip(_match.Id, _ship.Id);
        _context.Events.Publish(new ShipDestroyed(_match.Id, _ship.Id, _ship.OwnerId));
    }
}

public sealed class EliminatePlayerCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IAccount _account;
    private readonly IGameplayContext _context;

    public EliminatePlayerCommand(IMatch match, IAccount account, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Players can only be eliminated in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetAccount(_match.Id, _account.PlayerId), _account))
            throw new InvalidOperationException($"Account '{_account.PlayerId}' does not belong to match '{_match.Id}'.");

        if (_account.Eliminated)
            return;

        _account.EliminationOrder = 1 + _context.Gameplay.GetAccounts(_match.Id).Count(account => account.Eliminated);
        _account.Eliminated = true;
        _context.Events.Publish(new PlayerEliminated(_match.Id, _account.PlayerId));
    }
}

public sealed class FinishMatchCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public FinishMatchCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;

        MatchStateMachine.EnsureTransition(_match.State, MatchState.Finished);

        var standings = MatchStandings.Calculate(_match.Id, _context.Gameplay);
        var winner = standings[1].Place == 1 ? string.Empty : standings[0].PlayerId;

        _match.State = MatchState.Finished;
        _context.Events.Publish(new MatchFinished(_match.Id, winner, standings));
    }
}

public sealed class AbortMatchCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public AbortMatchCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State is MatchState.Finished or MatchState.Cancelled or MatchState.Aborted)
            return;

        MatchStateMachine.EnsureTransition(_match.State, MatchState.Aborted);
        _match.State = MatchState.Aborted;
        _context.Timer.Cancel(_match.Id);
        _match.ServerId = string.Empty;
        if (string.IsNullOrEmpty(_match.CancellationReason))
            _match.CancellationReason = "Server stopped immediately";
        _context.Events.Publish(new MatchAborted(_match.Id, _match.CancellationReason));
    }
}
