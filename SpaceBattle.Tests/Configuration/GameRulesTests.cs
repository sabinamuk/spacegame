using SpaceBattle.Lib.Configuration;

namespace SpaceBattle.Tests.Configuration;

public class GameRulesTests
{
    [Fact]
    public void Defaults_match_design()
    {
        var rules = GameRules.Default;

        Assert.Equal(10, rules.FieldWidth);
        Assert.Equal(10, rules.FieldHeight);
        Assert.Equal(1, rules.ShipSpeed);
        Assert.Equal(2, rules.ProjectileSpeed);
        Assert.Equal(25, rules.ProjectileDamage);
        Assert.Equal(10, rules.CollisionDamage);
        Assert.Equal(5, rules.AmmoPerShip);
        Assert.Equal(3, rules.CooldownTicks);
        Assert.Equal(10, rules.ProjectileLifetimeTicks);
        Assert.Equal(100, rules.ShipHp);
        Assert.Equal(TimeSpan.FromSeconds(1), rules.TickInterval);
        Assert.Equal(30, rules.MatchSnapshotIntervalTicks);
        Assert.Equal(2, rules.MinPlayers);
        Assert.Equal(8, rules.MaxPlayers);
        Assert.Equal(TimeSpan.FromSeconds(20), rules.ConsentTimeout);
        Assert.Equal(300, rules.StartingFunds);
        Assert.Equal(100, rules.ShipPrice);
        Assert.Equal(50, rules.IncomeAmount);
        Assert.Equal(TimeSpan.FromSeconds(30), rules.IncomeInterval);
        Assert.Equal(TimeSpan.FromMinutes(10), rules.MatchDuration);
    }
}
