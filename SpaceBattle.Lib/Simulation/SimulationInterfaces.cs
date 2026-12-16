namespace SpaceBattle.Lib.Simulation;

public interface IField
{
    int Width { get; set; }

    int Height { get; set; }

    string[] Ships { get; set; }

    string[] Projectiles { get; set; }

    string[] Territories { get; set; }

    string[] IncomeSources { get; set; }
}

public interface IShip
{
    string Id { get; set; }

    string OwnerId { get; set; }

    int X { get; set; }

    int Y { get; set; }

    int Heading { get; set; }

    int Hp { get; set; }

    int Ammo { get; set; }

    int Cooldown { get; set; }

    bool Destroyed { get; set; }
}

public interface IProjectile
{
    string Id { get; set; }

    string OwnerId { get; set; }

    int X { get; set; }

    int Y { get; set; }

    int Dx { get; set; }

    int Dy { get; set; }

    int Damage { get; set; }

    int Ttl { get; set; }
}
