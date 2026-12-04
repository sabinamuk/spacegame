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

    public int MinPlayers { get; init; } = 2;

    public int MaxPlayers { get; init; } = 8;

    public TimeSpan ConsentTimeout { get; init; } = TimeSpan.FromSeconds(20);

    public static GameRules Default { get; } = new();
}
