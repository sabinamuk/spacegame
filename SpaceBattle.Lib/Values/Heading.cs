using System.Globalization;

namespace SpaceBattle.Lib.Values;

public readonly record struct Heading
{
    public int Value { get; }

    public Heading(int value)
    {
        if (value is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(value), "Heading must be between 0 and 3.");

        Value = value;
    }

    public static Heading North => new(0);

    public static Heading East => new(1);

    public static Heading South => new(2);

    public static Heading West => new(3);

    public (int Dx, int Dy) ToVector() => Value switch
    {
        0 => (0, -1),
        1 => (1, 0),
        2 => (0, 1),
        3 => (-1, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(Value), "Heading must be between 0 and 3.")
    };

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
