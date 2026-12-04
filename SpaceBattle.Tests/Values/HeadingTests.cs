using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Values;

public class HeadingTests
{
    [Theory]
    [InlineData(0, 0, -1)]
    [InlineData(1, 1, 0)]
    [InlineData(2, 0, 1)]
    [InlineData(3, -1, 0)]
    public void Vector_matches_direction(int heading, int dx, int dy)
    {
        Assert.Equal((dx, dy), new Heading(heading).ToVector());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Invalid_heading_throws(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Heading(value));
    }

    [Fact]
    public void Named_directions_are_consistent()
    {
        Assert.Equal(new Heading(0), Heading.North);
        Assert.Equal(new Heading(1), Heading.East);
        Assert.Equal(new Heading(2), Heading.South);
        Assert.Equal(new Heading(3), Heading.West);
    }
}
