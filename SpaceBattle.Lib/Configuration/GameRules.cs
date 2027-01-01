namespace SpaceBattle.Lib.Configuration;

public sealed class GameRules
{
    public int FieldWidth { get; init; } = 10;

    public int FieldHeight { get; init; } = 10;

    public int ShipSpeed { get; init; } = 1;

    public int ProjectileSpeed { get; init; } = 2;

    public int ProjectileDamage { get; init; } = 25;

    public int CollisionDamage { get; init; } = 10;

    public int AmmoPerShip { get; init; } = 5;

    public int CooldownTicks { get; init; } = 3;

    public int ProjectileLifetimeTicks { get; init; } = 10;

    public int ShipHp { get; init; } = 100;

    public TimeSpan TickInterval { get; init; } = TimeSpan.FromSeconds(1);

    public int MinPlayers { get; init; } = 2;

    public int MaxPlayers { get; init; } = 8;

    public TimeSpan ConsentTimeout { get; init; } = TimeSpan.FromSeconds(20);

    public const int DefaultStartingElo = 1000;

    public int StartingElo { get; init; } = DefaultStartingElo;

    public int StartingFunds { get; init; } = 300;

    public int ShipPrice { get; init; } = 100;

    public int IncomeAmount { get; init; } = 50;

    public TimeSpan IncomeInterval { get; init; } = TimeSpan.FromSeconds(30);

    public TimeSpan MatchDuration { get; init; } = TimeSpan.FromMinutes(10);

    public TimeSpan SnapshotInterval { get; init; } = TimeSpan.FromSeconds(10);

    public static GameRules Default { get; } = new();
}
