using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Values;

public class MoneyTests
{
    [Fact]
    public void Negative_amount_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(-1));
    }

    [Fact]
    public void Addition_returns_sum()
    {
        Assert.Equal(new Money(30), new Money(10) + new Money(20));
    }

    [Fact]
    public void Subtraction_returns_difference()
    {
        Assert.Equal(new Money(10), new Money(30) - new Money(20));
    }

    [Fact]
    public void Subtraction_below_zero_throws()
    {
        Assert.Throws<InvalidOperationException>(() => new Money(10) - new Money(20));
    }

    [Fact]
    public void Comparison_orders_by_amount()
    {
        Assert.True(new Money(20) > new Money(10));
        Assert.True(new Money(10) < new Money(20));
        Assert.True(new Money(10) <= new Money(10));
        Assert.True(new Money(10) >= new Money(10));
    }
}
