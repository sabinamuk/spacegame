using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Values;

public class ValueTextTests
{
    [Fact]
    public void Identifiers_and_usernames_keep_their_canonical_text()
    {
        Assert.Equal("player", new PlayerId(" player ").ToString());
        Assert.Equal("player", new Username(" player ").ToString());
        Assert.Equal("match", new MatchId(" match ").ToString());
        Assert.Equal("ship", new ShipId(" ship ").ToString());
        Assert.Equal("shot", new ProjectileId(" shot ").ToString());
    }

    [Fact]
    public void Numeric_values_have_culture_independent_text()
    {
        Assert.Equal("0", Money.Zero.ToString());
        Assert.Equal("2", Heading.South.ToString());
    }
}
