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
}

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

public sealed class GameplayContext : IGameplayContext
{
    public GameplayContext(
        IGameplayStore gameplay,
        IMatchStore matches,
        IMatchTimer timer,
        IEventBus events,
        ICommandFactory factory,
        GameRules rules)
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
        Rules = rules;
    }

    public IGameplayStore Gameplay { get; }

    public IMatchStore Matches { get; }

    public IMatchTimer Timer { get; }

    public IEventBus Events { get; }

    public ICommandFactory Factory { get; }

    public GameRules Rules { get; }
}
