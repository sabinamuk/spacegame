using SpaceBattle.Lib.Commands;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Lib.Simulation;

public interface ITerritory
{
    string Id { get; }

    int X { get; }

    int Y { get; }

    string OwnerId { get; set; }

    string[] IncomeSources { get; }
}

public interface IIncomeSource
{
    string Id { get; }

    int X { get; }

    int Y { get; }

    string OwnerId { get; set; }

    int Amount { get; }
}

public interface IAccount
{
    string PlayerId { get; }

    Money Balance { get; set; }

    bool Eliminated { get; set; }

    int EliminationOrder { get; set; }

    int Elo { get; set; }
}

public interface IDamage
{
    int Amount { get; }
}

public sealed record Damage(int Amount) : IDamage;

public interface IGameplayStore
{
    IField Prepare(IMatch match, GameRules rules);

    IField GetField(string matchId);

    IReadOnlyList<ITerritory> GetTerritories(string matchId);

    ITerritory GetTerritory(string matchId, string territoryId);

    IReadOnlyList<IIncomeSource> GetIncomeSources(string matchId);

    IIncomeSource GetIncomeSource(string matchId, string sourceId);

    IAccount GetAccount(string matchId, string playerId);

    IReadOnlyList<IAccount> GetAccounts(string matchId);

    IShip CreateShip(string matchId, string ownerId, int x, int y, int heading, GameRules rules);

    IReadOnlyList<IShip> GetShips(string matchId);

    IShip GetShip(string matchId, string shipId);

    void RemoveShip(string matchId, string shipId);

    IProjectile CreateProjectile(string matchId, string ownerId, int x, int y, int dx, int dy, int damage, int ttl);

    IReadOnlyList<IProjectile> GetProjectiles(string matchId);

    IProjectile GetProjectile(string matchId, string projectileId);

    void RemoveProjectile(string matchId, string projectileId);
}

public interface IMatchStateStore : IGameplayStore
{
    int GetTick(string matchId);

    void IncrementTick(string matchId);

    void Restore(string matchId, MatchStateDto state);
}

public interface IMatchSnapshotContext
{
    IMatchSnapshot Snapshots { get; }
}

public interface IGameplayContext
{
    IGameplayStore Gameplay { get; }

    IMatchStore Matches { get; }

    IMatchTimer Timer { get; }

    IEventBus Events { get; }

    ICommandFactory Factory { get; }

    GameRules Rules { get; }
}

public sealed class GameplayContext : IGameplayContext, IMatchSnapshotContext
{
    public GameplayContext(
        IGameplayStore gameplay,
        IMatchStore matches,
        IMatchTimer timer,
        IEventBus events,
        ICommandFactory factory,
        GameRules rules,
        IMatchSnapshot? snapshots = null)
    {
        ArgumentNullException.ThrowIfNull(gameplay);
        ArgumentNullException.ThrowIfNull(matches);
        ArgumentNullException.ThrowIfNull(timer);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(rules);

        Gameplay = gameplay;
        Matches = matches;
        Timer = timer;
        Events = events;
        Factory = factory;
        Snapshots = snapshots ?? new InMemoryMatchSnapshot();
        Rules = rules;
    }

    public IGameplayStore Gameplay { get; }

    public IMatchStore Matches { get; }

    public IMatchTimer Timer { get; }

    public IEventBus Events { get; }

    public ICommandFactory Factory { get; }

    public IMatchSnapshot Snapshots { get; }

    public GameRules Rules { get; }
}
