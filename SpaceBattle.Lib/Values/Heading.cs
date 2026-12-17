using System.Globalization;

namespace SpaceBattle.Lib.Values;

public interface IHeading
{
    int Value { get; }

    (int Dx, int Dy) ToVector();
}

public readonly record struct Heading : IHeading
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

    private static readonly (int Dx, int Dy)[] Vectors =
    {
        (0, -1),
        (1, 0),
        (0, 1),
        (-1, 0)
    };

    public (int Dx, int Dy) ToVector() => Vectors[Value];

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
