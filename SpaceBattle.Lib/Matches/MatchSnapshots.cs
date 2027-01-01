using SpaceBattle.Lib.Configuration;

namespace SpaceBattle.Lib.Matches;

public sealed record MatchStateDto(
    int Tick,
    ShipStateDto[] Ships,
    ProjectileStateDto[] Projectiles,
    TerritoryStateDto[] Territories,
    IncomeSourceStateDto[] IncomeSources,
    AccountStateDto[] Balances,
    TimeSpan RemainingTime);

public sealed record ShipStateDto(
    string Id,
    string OwnerId,
    int X,
    int Y,
    int Heading,
    int Hp,
    int Ammo,
    int Cooldown,
    bool Destroyed);

public sealed record ProjectileStateDto(
    string Id,
    string OwnerId,
    int X,
    int Y,
    int Dx,
    int Dy,
    int Damage,
    int Ttl);

public sealed record TerritoryStateDto(
    string Id,
    int X,
    int Y,
    string OwnerId,
    string[] IncomeSources);

public sealed record IncomeSourceStateDto(
    string Id,
    int X,
    int Y,
    string OwnerId,
    int Amount);

public sealed record AccountStateDto(
    string PlayerId,
    int Balance,
    bool Eliminated,
    int EliminationOrder = 0,
    int Elo = GameRules.DefaultStartingElo);

public interface IMatchSnapshot
{
    void Save(string matchId, MatchStateDto state);

    MatchStateDto Get(string matchId);
}

public sealed class InMemoryMatchSnapshot : IMatchSnapshot
{
    private readonly Dictionary<string, MatchStateDto> _snapshots = new(StringComparer.Ordinal);

    public void Save(string matchId, MatchStateDto state)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(matchId);
        ArgumentNullException.ThrowIfNull(state);
        _snapshots[matchId] = Copy(state);
    }

    public MatchStateDto Get(string matchId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(matchId);

        return _snapshots.TryGetValue(matchId, out var state)
            ? Copy(state)
            : throw new KeyNotFoundException($"Snapshot for match '{matchId}' is not available.");
    }

    private static MatchStateDto Copy(MatchStateDto state) =>
        state with
        {
            Ships = state.Ships.ToArray(),
            Projectiles = state.Projectiles.ToArray(),
            Territories = state.Territories
                .Select(territory => territory with { IncomeSources = territory.IncomeSources.ToArray() })
                .ToArray(),
            IncomeSources = state.IncomeSources.ToArray(),
            Balances = state.Balances.ToArray()
        };
}

public sealed record MatchSnapshotSaved(string MatchId, int Tick) : IEvent;
