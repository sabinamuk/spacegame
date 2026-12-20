using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Lib.Simulation;

public sealed class InMemoryGameplayStore : IGameplayStore
{
    private readonly Dictionary<string, GameState> _games = new(StringComparer.Ordinal);

    public IField Prepare(IMatch match, GameRules rules)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(rules);

        if (_games.ContainsKey(match.Id))
            throw new InvalidOperationException($"Field for match '{match.Id}' is already prepared.");

        var territories = new Dictionary<string, ITerritory>(StringComparer.Ordinal);
        var sources = new Dictionary<string, IIncomeSource>(StringComparer.Ordinal);
        var accounts = new Dictionary<string, IAccount>(StringComparer.Ordinal);
        var players = match.Players;

        foreach (var playerId in players)
            accounts.Add(playerId, new Account(playerId, new Money(rules.StartingFunds)));

        for (var y = 0; y < rules.FieldHeight; y++)
        {
            for (var x = 0; x < rules.FieldWidth; x++)
            {
                var index = y * rules.FieldWidth + x;
                var owner = index < players.Length ? players[index] : string.Empty;
                var territoryId = $"t-{x}-{y}";
                var sourceIds = new List<string>();

                if (owner.Length > 0)
                {
                    var sourceId = $"s-{x}-{y}";
                    sources.Add(sourceId, new IncomeSource(sourceId, x, y, owner, rules.IncomeAmount));
                    sourceIds.Add(sourceId);
                }

                territories.Add(territoryId, new Territory(territoryId, x, y, owner, sourceIds.ToArray()));
            }
        }

        var field = new Field(rules.FieldWidth, rules.FieldHeight, territories.Keys.ToArray(), sources.Keys.ToArray());
        _games.Add(match.Id, new GameState(field, territories, sources, accounts, rules.MatchDuration));
        return field;
    }

    public IField GetField(string matchId) => Game(matchId).Field;

    public MatchStateDto CaptureState(string matchId)
    {
        var game = Game(matchId);
        var incomes = game.Accounts.Keys.ToDictionary(
            playerId => playerId,
            playerId => game.Sources.Values
                .Where(source => source.OwnerId == playerId)
                .Sum(source => source.Amount),
            StringComparer.Ordinal);
        var balances = game.Accounts.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.Balance.Amount,
            StringComparer.Ordinal);

        return new MatchStateDto(
            matchId,
            game.Tick,
            game.RemainingTime,
            game.Field.Width,
            game.Field.Height,
            game.NextShipId,
            game.NextProjectileId,
            game.Ships.Values
                .Select(ship => new ShipStateDto(
                    ship.Id,
                    ship.OwnerId,
                    ship.X,
                    ship.Y,
                    ship.Heading,
                    ship.Hp,
                    ship.Ammo,
                    ship.Cooldown,
                    ship.Destroyed))
                .ToArray(),
            game.Projectiles.Values
                .Select(projectile => new ProjectileStateDto(
                    projectile.Id,
                    projectile.OwnerId,
                    projectile.X,
                    projectile.Y,
                    projectile.Dx,
                    projectile.Dy,
                    projectile.Damage,
                    projectile.Ttl))
                .ToArray(),
            game.Territories.Values
                .Select(territory => new TerritoryStateDto(
                    territory.Id,
                    territory.X,
                    territory.Y,
                    territory.OwnerId,
                    territory.IncomeSources.ToArray()))
                .ToArray(),
            game.Sources.Values
                .Select(source => new IncomeSourceStateDto(
                    source.Id,
                    source.X,
                    source.Y,
                    source.OwnerId,
                    source.Amount))
                .ToArray(),
            incomes,
            balances,
            game.Accounts.Values
                .Where(account => account.Eliminated)
                .Select(account => account.PlayerId)
                .ToArray());
    }

    public void RestoreState(MatchStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(state.MatchId);

        if (state.Tick < 0 ||
            state.RemainingTime < TimeSpan.Zero ||
            state.FieldWidth <= 0 ||
            state.FieldHeight <= 0 ||
            state.NextShipId <= 0 ||
            state.NextProjectileId <= 0)
        {
            throw new InvalidDataException("Snapshot contains invalid tick, time, field, or identifier values.");
        }

        var snapshot = state.Copy();
        var incomeSources = snapshot.IncomeSources.ToDictionary(
            source => source.Id,
            source => (IIncomeSource)new IncomeSource(
                source.Id,
                source.X,
                source.Y,
                source.OwnerId,
                source.Amount),
            StringComparer.Ordinal);
        var territories = snapshot.Territories.ToDictionary(
            territory => territory.Id,
            territory => (ITerritory)new Territory(
                territory.Id,
                territory.X,
                territory.Y,
                territory.OwnerId,
                territory.IncomeSources),
            StringComparer.Ordinal);
        var accounts = CreateAccounts(snapshot);
        ValidateEconomy(snapshot, accounts, incomeSources);

        ValidateSnapshotReferences(snapshot, accounts, territories, incomeSources);

        var ships = snapshot.Ships.ToDictionary(
            ship => ship.Id,
            ship => (IShip)CreateShip(ship),
            StringComparer.Ordinal);
        var projectiles = snapshot.Projectiles.ToDictionary(
            projectile => projectile.Id,
            projectile => (IProjectile)CreateProjectile(projectile),
            StringComparer.Ordinal);

        var field = new Field(
            snapshot.FieldWidth,
            snapshot.FieldHeight,
            territories.Keys.ToArray(),
            incomeSources.Keys.ToArray())
        {
            Ships = ships.Keys.ToArray(),
            Projectiles = projectiles.Keys.ToArray()
        };
        var game = new GameState(field, territories, incomeSources, accounts, snapshot.RemainingTime, ships, projectiles)
        {
            Tick = snapshot.Tick,
            NextShipId = snapshot.NextShipId,
            NextProjectileId = snapshot.NextProjectileId
        };

        _games[snapshot.MatchId] = game;
    }

    public long AdvanceTick(string matchId, TimeSpan tickInterval)
    {
        if (tickInterval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(tickInterval), "Tick interval must be positive.");

        var game = Game(matchId);
        game.Tick = checked(game.Tick + 1);
        game.RemainingTime = game.RemainingTime > tickInterval
            ? game.RemainingTime - tickInterval
            : TimeSpan.Zero;
        return game.Tick;
    }

    public IReadOnlyList<ITerritory> GetTerritories(string matchId) => Game(matchId).Territories.Values.ToList();

    public ITerritory GetTerritory(string matchId, string territoryId) =>
        Game(matchId).Territories.TryGetValue(territoryId, out var territory)
            ? territory
            : throw new KeyNotFoundException($"Territory '{territoryId}' is not part of match '{matchId}'.");

    public IReadOnlyList<IIncomeSource> GetIncomeSources(string matchId) => Game(matchId).Sources.Values.ToList();

    public IIncomeSource GetIncomeSource(string matchId, string sourceId) =>
        Game(matchId).Sources.TryGetValue(sourceId, out var source)
            ? source
            : throw new KeyNotFoundException($"Income source '{sourceId}' is not part of match '{matchId}'.");

    public IAccount GetAccount(string matchId, string playerId) =>
        Game(matchId).Accounts.TryGetValue(playerId, out var account)
            ? account
            : throw new KeyNotFoundException($"Account '{playerId}' is not part of match '{matchId}'.");

    public IReadOnlyList<IAccount> GetAccounts(string matchId) => Game(matchId).Accounts.Values.ToList();

    public IShip CreateShip(string matchId, string ownerId, int x, int y, int heading, GameRules rules)
    {
        var game = Game(matchId);
        var id = $"ship-{game.NextShipId++}";
        var ship = new Ship(id, ownerId, x, y, heading, rules.ShipHp, rules.AmmoPerShip);
        game.Ships.Add(id, ship);
        game.Field.Ships = game.Ships.Keys.ToArray();
        return ship;
    }

    public IReadOnlyList<IShip> GetShips(string matchId) => Game(matchId).Ships.Values.ToList();

    public IShip GetShip(string matchId, string shipId) =>
        Game(matchId).Ships.TryGetValue(shipId, out var ship)
            ? ship
            : throw new KeyNotFoundException($"Ship '{shipId}' is not part of match '{matchId}'.");

    public void RemoveShip(string matchId, string shipId)
    {
        var game = Game(matchId);

        if (game.Ships.Remove(shipId))
            game.Field.Ships = game.Ships.Keys.ToArray();
    }

    public IProjectile CreateProjectile(
        string matchId,
        string ownerId,
        int x,
        int y,
        int dx,
        int dy,
        int damage,
        int ttl)
    {
        var game = Game(matchId);
        var id = $"projectile-{game.NextProjectileId++}";
        var projectile = new Projectile(id, ownerId, x, y, dx, dy, damage, ttl);
        game.Projectiles.Add(id, projectile);
        game.Field.Projectiles = game.Projectiles.Keys.ToArray();
        return projectile;
    }

    public IReadOnlyList<IProjectile> GetProjectiles(string matchId) => Game(matchId).Projectiles.Values.ToList();

    public IProjectile GetProjectile(string matchId, string projectileId) =>
        Game(matchId).Projectiles.TryGetValue(projectileId, out var projectile)
            ? projectile
            : throw new KeyNotFoundException($"Projectile '{projectileId}' is not part of match '{matchId}'.");

    public void RemoveProjectile(string matchId, string projectileId)
    {
        var game = Game(matchId);

        if (game.Projectiles.Remove(projectileId))
            game.Field.Projectiles = game.Projectiles.Keys.ToArray();
    }

    private GameState Game(string matchId) =>
        _games.TryGetValue(matchId, out var game)
            ? game
            : throw new KeyNotFoundException($"Field for match '{matchId}' is not prepared.");

    private static Dictionary<string, IAccount> CreateAccounts(MatchStateDto state)
    {
        var eliminatedPlayers = state.EliminatedPlayers.ToHashSet(StringComparer.Ordinal);
        if (eliminatedPlayers.Count != state.EliminatedPlayers.Length ||
            eliminatedPlayers.Any(playerId => !state.Balances.ContainsKey(playerId)))
        {
            throw new InvalidDataException("Snapshot contains duplicate or unknown eliminated players.");
        }

        var accounts = new Dictionary<string, IAccount>(StringComparer.Ordinal);
        foreach (var (playerId, balance) in state.Balances)
        {
            var account = new Account(playerId, new Money(balance))
            {
                Eliminated = eliminatedPlayers.Contains(playerId)
            };
            accounts.Add(playerId, account);
        }

        return accounts;
    }

    private static void ValidateEconomy(
        MatchStateDto state,
        IReadOnlyDictionary<string, IAccount> accounts,
        IReadOnlyDictionary<string, IIncomeSource> incomeSources)
    {
        if (state.Incomes.Count != accounts.Count ||
            accounts.Values.Any(account =>
                !state.Incomes.TryGetValue(account.PlayerId, out var income) ||
                income != incomeSources.Values
                    .Where(source => source.OwnerId == account.PlayerId)
                    .Sum(source => source.Amount)))
        {
            throw new InvalidDataException("Snapshot incomes do not match account players and owned sources.");
        }
    }

    private static void ValidateSnapshotReferences(
        MatchStateDto state,
        IReadOnlyDictionary<string, IAccount> accounts,
        IReadOnlyDictionary<string, ITerritory> territories,
        IReadOnlyDictionary<string, IIncomeSource> incomeSources)
    {
        var players = accounts.Keys.ToHashSet(StringComparer.Ordinal);
        if (territories.Values.Any(territory =>
                (territory.OwnerId.Length > 0 && !players.Contains(territory.OwnerId)) ||
                territory.IncomeSources.Any(sourceId => !incomeSources.ContainsKey(sourceId))) ||
            incomeSources.Values.Any(source => !players.Contains(source.OwnerId)) ||
            state.Ships.Any(ship => !players.Contains(ship.OwnerId)) ||
            state.Projectiles.Any(projectile => !players.Contains(projectile.OwnerId)))
        {
            throw new InvalidDataException("Snapshot references an unknown player or income source.");
        }
    }

    private static IShip CreateShip(ShipStateDto state)
    {
        return new Ship(state.Id, state.OwnerId, state.X, state.Y, state.Heading, state.Hp, state.Ammo)
        {
            Cooldown = state.Cooldown,
            Destroyed = state.Destroyed
        };
    }

    private static IProjectile CreateProjectile(ProjectileStateDto state)
    {
        return new Projectile(
            state.Id,
            state.OwnerId,
            state.X,
            state.Y,
            state.Dx,
            state.Dy,
            state.Damage,
            state.Ttl);
    }

    private sealed class GameState
    {
        public GameState(
            IField field,
            IReadOnlyDictionary<string, ITerritory> territories,
            IReadOnlyDictionary<string, IIncomeSource> sources,
            IReadOnlyDictionary<string, IAccount> accounts,
            TimeSpan remainingTime,
            Dictionary<string, IShip>? ships = null,
            Dictionary<string, IProjectile>? projectiles = null)
        {
            Field = field;
            Territories = territories;
            Sources = sources;
            Accounts = accounts;
            RemainingTime = remainingTime;
            Ships = ships ?? new Dictionary<string, IShip>(StringComparer.Ordinal);
            Projectiles = projectiles ?? new Dictionary<string, IProjectile>(StringComparer.Ordinal);
        }

        public IField Field { get; }

        public IReadOnlyDictionary<string, ITerritory> Territories { get; }

        public IReadOnlyDictionary<string, IIncomeSource> Sources { get; }

        public IReadOnlyDictionary<string, IAccount> Accounts { get; }

        public long Tick { get; set; }

        public TimeSpan RemainingTime { get; set; }

        public Dictionary<string, IShip> Ships { get; }

        public Dictionary<string, IProjectile> Projectiles { get; }

        public int NextShipId { get; set; } = 1;

        public int NextProjectileId { get; set; } = 1;
    }
}
