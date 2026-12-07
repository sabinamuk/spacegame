using SpaceBattle.Lib;

namespace SpaceBattle.Tests;

public class AngleConversionTests
{
    [Fact]
    public void Implicit_conversion_returns_radians()
    {
        var angle = new Angle(2, 8);

        Assert.Equal(Math.PI / 2, (double)angle, 10);
    }
}
