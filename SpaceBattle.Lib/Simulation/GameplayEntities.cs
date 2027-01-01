using SpaceBattle.Lib.Values;

namespace SpaceBattle.Lib.Simulation;

public sealed class Field : IField
{
    public Field(int width, int height, string[] territories, string[] incomeSources)
    {
        Width = width;
        Height = height;
        Territories = territories;
        IncomeSources = incomeSources;
    }

    public int Width { get; set; }

    public int Height { get; set; }

    public string[] Ships { get; set; } = Array.Empty<string>();

    public string[] Projectiles { get; set; } = Array.Empty<string>();

    public string[] Territories { get; set; }

    public string[] IncomeSources { get; set; }
}

public sealed class Territory : ITerritory
{
    public Territory(string id, int x, int y, string ownerId, string[] incomeSources)
    {
        Id = id;
        X = x;
        Y = y;
        OwnerId = ownerId;
        IncomeSources = incomeSources;
    }

    public string Id { get; }

    public int X { get; }

    public int Y { get; }

    public string OwnerId { get; set; }

    public string[] IncomeSources { get; }
}

public sealed class IncomeSource : IIncomeSource
{
    public IncomeSource(string id, int x, int y, string ownerId, int amount)
    {
        Id = id;
        X = x;
        Y = y;
        OwnerId = ownerId;
        Amount = amount;
    }

    public string Id { get; }

    public int X { get; }

    public int Y { get; }

    public string OwnerId { get; set; }

    public int Amount { get; }
}

public sealed class Account : IAccount
{
    public Account(string playerId, Money balance)
    {
        PlayerId = playerId;
        Balance = balance;
    }

    public string PlayerId { get; }

    public Money Balance { get; set; }

    public bool Eliminated { get; set; }

    public int EliminationOrder { get; set; }

    public int Elo { get; set; }
}

public sealed class Ship : IShip
{
    public Ship(string id, string ownerId, int x, int y, int heading, int hp, int ammo)
    {
        Id = id;
        OwnerId = ownerId;
        X = x;
        Y = y;
        Heading = heading;
        Hp = hp;
        Ammo = ammo;
    }

    public string Id { get; set; }

    public string OwnerId { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public int Heading { get; set; }

    public int Hp { get; set; }

    public int Ammo { get; set; }

    public int Cooldown { get; set; }

    public bool Destroyed { get; set; }
}

public sealed class Projectile : IProjectile
{
    public Projectile(string id, string ownerId, int x, int y, int dx, int dy, int damage, int ttl)
    {
        Id = id;
        OwnerId = ownerId;
        X = x;
        Y = y;
        Dx = dx;
        Dy = dy;
        Damage = damage;
        Ttl = ttl;
    }

    public string Id { get; set; }

    public string OwnerId { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public int Dx { get; set; }

    public int Dy { get; set; }

    public int Damage { get; set; }

    public int Ttl { get; set; }
}
