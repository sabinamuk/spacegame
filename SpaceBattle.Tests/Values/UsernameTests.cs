using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Values;

public class UsernameTests
{
    [Fact]
    public void Valid_username_is_trimmed()
    {
        Assert.Equal("player_1", new Username("  player_1  ").Value);
    }

    [Fact]
    public void Empty_username_throws()
    {
        Assert.Throws<ArgumentException>(() => new Username("   "));
    }

    [Fact]
    public void Too_short_username_throws()
    {
        Assert.Throws<ArgumentException>(() => new Username("ab"));
    }

    [Fact]
    public void Too_long_username_throws()
    {
        Assert.Throws<ArgumentException>(() => new Username(new string('a', 33)));
    }

    [Fact]
    public void Invalid_symbol_throws()
    {
        Assert.Throws<ArgumentException>(() => new Username("player one"));
    }
}
