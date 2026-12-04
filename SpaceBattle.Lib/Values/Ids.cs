namespace SpaceBattle.Lib.Values;

public sealed record MatchId
{
    public string Value { get; }

    public MatchId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Match identifier cannot be empty.", nameof(value));

        Value = value.Trim();
    }

    public override string ToString() => Value;
}

public sealed record PlayerId
{
    public string Value { get; }

    public PlayerId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Player identifier cannot be empty.", nameof(value));

        Value = value.Trim();
    }

    public override string ToString() => Value;
}

public sealed record ShipId
{
    public string Value { get; }

    public ShipId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Ship identifier cannot be empty.", nameof(value));

        Value = value.Trim();
    }

    public override string ToString() => Value;
}

public sealed record ProjectileId
{
    public string Value { get; }

    public ProjectileId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Projectile identifier cannot be empty.", nameof(value));

        Value = value.Trim();
    }

    public override string ToString() => Value;
}
