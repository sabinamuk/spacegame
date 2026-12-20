namespace SpaceBattle.Lib.Matches;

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

public sealed record MatchStateDto(
    string MatchId,
    long Tick,
    TimeSpan RemainingTime,
    int FieldWidth,
    int FieldHeight,
    int NextShipId,
    int NextProjectileId,
    ShipStateDto[] Ships,
    ProjectileStateDto[] Projectiles,
    TerritoryStateDto[] Territories,
    IncomeSourceStateDto[] IncomeSources,
    Dictionary<string, int> Incomes,
    Dictionary<string, int> Balances,
    string[] EliminatedPlayers)
{
    public MatchStateDto Copy()
    {
        return this with
        {
            Ships = Ships.ToArray(),
            Projectiles = Projectiles.ToArray(),
            Territories = Territories
                .Select(territory => territory with { IncomeSources = territory.IncomeSources.ToArray() })
                .ToArray(),
            IncomeSources = IncomeSources.ToArray(),
            Incomes = new Dictionary<string, int>(Incomes, StringComparer.Ordinal),
            Balances = new Dictionary<string, int>(Balances, StringComparer.Ordinal),
            EliminatedPlayers = EliminatedPlayers.ToArray()
        };
    }
}
