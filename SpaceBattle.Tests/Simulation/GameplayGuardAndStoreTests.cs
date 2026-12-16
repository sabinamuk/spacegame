using SpaceBattle.Lib;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Simulation;

public class GameplayGuardAndStoreTests
{
    [Fact]
    public void Prepare_before_start_throws()
    {
        var feature = new GameplayFeature();
        var match = feature.Match.CreateMatch("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.PrepareGameFieldCommand", match, feature.Context)
            .Execute());
    }

    [Fact]
    public void Capture_and_owner_change_before_start_throw()
    {
        var feature = new GameplayFeature();
        var match = feature.Match.CreateMatch("m1", "p1", "p2");
        var territory = new Territory("t-0-0", 0, 0, "p1", Array.Empty<string>());
        var source = new IncomeSource("s-0-0", 0, 0, "p1", 50);
        var p2 = new Account("p2", new Money(300));

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.CaptureTerritoryCommand", match, territory, p2, feature.Context)
            .Execute());

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.ChangeIncomeSourceOwnerCommand", match, source, p2, feature.Context)
            .Execute());
    }

    [Fact]
    public void Income_commands_before_or_after_start_do_nothing()
    {
        var feature = new GameplayFeature();
        var match = feature.Match.CreateMatch("m1", "p1", "p2");
        var source = new IncomeSource("s-0-0", 0, 0, "p1", 50);
        var account = new Account("p1", new Money(300));

        feature.Context.Factory.Create("Commands.ProduceIncomeCommand", match, feature.Context).Execute();
        feature.Context.Factory.Create("Commands.AccreditIncomeCommand", match, account, source, feature.Context).Execute();
        feature.Context.Factory.Create("Commands.ExpireMatchTimeCommand", match, feature.Context).Execute();

        Assert.Equal(new Money(300), account.Balance);
        Assert.Equal(1, feature.Match.Scheduler.Pending);
    }

    [Fact]
    public void Preparing_field_twice_throws()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(() => feature.Gameplay.Prepare(match, GameRules.Default));
    }

    [Fact]
    public void Unknown_gameplay_lookups_throw()
    {
        var feature = new GameplayFeature();

        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetField("m1"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetTerritories("m1"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetTerritory("m1", "t-0-0"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetIncomeSources("m1"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetIncomeSource("m1", "s-0-0"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetAccount("m1", "p1"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetAccounts("m1"));
    }

    [Fact]
    public void Unknown_items_inside_prepared_game_throw()
    {
        var feature = new GameplayFeature();
        feature.StartMatch("m1", "p1", "p2");

        Assert.Equal(100, feature.Gameplay.GetTerritories("m1").Count);
        Assert.Equal(2, feature.Gameplay.GetIncomeSources("m1").Count);
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetTerritory("m1", "t-99-99"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetIncomeSource("m1", "s-99-99"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetAccount("m1", "p9"));
    }

    [Fact]
    public void Capture_with_foreign_account_or_territory_throws()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var territory = feature.Gameplay.GetTerritory("m1", "t-0-0");
        var p2 = feature.Gameplay.GetAccount("m1", "p2");
        var foreignAccount = new Account("p2", new Money(300));
        var foreignTerritory = new Territory("t-0-0", 0, 0, "p1", Array.Empty<string>());

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.CaptureTerritoryCommand", match, territory, foreignAccount, feature.Context)
            .Execute());

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.CaptureTerritoryCommand", match, foreignTerritory, p2, feature.Context)
            .Execute());
    }

    [Fact]
    public void Owner_change_with_foreign_source_or_account_throws()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var source = feature.Gameplay.GetIncomeSource("m1", "s-0-0");
        var p2 = feature.Gameplay.GetAccount("m1", "p2");
        var foreignAccount = new Account("p2", new Money(300));
        var foreignSource = new IncomeSource("s-0-0", 0, 0, "p1", 50);

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.ChangeIncomeSourceOwnerCommand", match, source, foreignAccount, feature.Context)
            .Execute());

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.ChangeIncomeSourceOwnerCommand", match, foreignSource, p2, feature.Context)
            .Execute());
    }
}
