using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Values;

public class IdsTests
{
    [Fact]
    public void Identifiers_trim_value()
    {
        Assert.Equal("m1", new MatchId(" m1 ").Value);
        Assert.Equal("p1", new PlayerId(" p1 ").Value);
        Assert.Equal("s1", new ShipId(" s1 ").Value);
        Assert.Equal("pr1", new ProjectileId(" pr1 ").Value);
    }

    [Fact]
    public void Empty_identifiers_throw()
    {
        Assert.Throws<ArgumentException>(() => new MatchId(" "));
        Assert.Throws<ArgumentException>(() => new PlayerId(""));
        Assert.Throws<ArgumentException>(() => new ShipId(""));
        Assert.Throws<ArgumentException>(() => new ProjectileId(""));
    }
}
