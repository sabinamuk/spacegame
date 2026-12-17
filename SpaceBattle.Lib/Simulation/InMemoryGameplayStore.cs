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
        _games.Add(match.Id, new GameState(field, territories, sources, accounts));
        return field;
    }

    public IField GetField(string matchId) => Game(matchId).Field;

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

    private sealed class GameState
    {
        public GameState(
            IField field,
            IReadOnlyDictionary<string, ITerritory> territories,
            IReadOnlyDictionary<string, IIncomeSource> sources,
            IReadOnlyDictionary<string, IAccount> accounts)
        {
            Field = field;
            Territories = territories;
            Sources = sources;
            Accounts = accounts;
        }

        public IField Field { get; }

        public IReadOnlyDictionary<string, ITerritory> Territories { get; }

        public IReadOnlyDictionary<string, IIncomeSource> Sources { get; }

        public IReadOnlyDictionary<string, IAccount> Accounts { get; }

        public Dictionary<string, IShip> Ships { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, IProjectile> Projectiles { get; } = new(StringComparer.Ordinal);

        public int NextShipId { get; set; } = 1;

        public int NextProjectileId { get; set; } = 1;
    }
}
