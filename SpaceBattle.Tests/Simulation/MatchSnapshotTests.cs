using System.Text.Json;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;

namespace SpaceBattle.Tests.Simulation;

public class MatchSnapshotTests
{
    [Fact]
    public void Match_state_dto_round_trips_through_json()
    {
        var state = new MatchStateDto(
            12,
            new[] { new ShipStateDto("ship-1", "p1", 2, 3, 1, 80, 4, 2, false) },
            new[] { new ProjectileStateDto("projectile-1", "p1", 4, 3, 2, 0, 25, 6) },
            new[] { new TerritoryStateDto("t-2-3", 2, 3, "p1", new[] { "s-2-3" }) },
            new[] { new IncomeSourceStateDto("s-2-3", 2, 3, "p1", 50) },
            new[] { new AccountStateDto("p1", 450, false) },
            TimeSpan.FromMinutes(3));

        var serialized = JsonSerializer.Serialize(state);
        var restored = JsonSerializer.Deserialize<MatchStateDto>(serialized);

        Assert.NotNull(restored);
        Assert.Equal(state.Tick, restored.Tick);
        Assert.Equal(state.Ships, restored.Ships);
        Assert.Equal(state.Projectiles, restored.Projectiles);
        var savedTerritory = Assert.Single(state.Territories);
        var restoredTerritory = Assert.Single(restored.Territories);
        Assert.Equal(savedTerritory.Id, restoredTerritory.Id);
        Assert.Equal(savedTerritory.X, restoredTerritory.X);
        Assert.Equal(savedTerritory.Y, restoredTerritory.Y);
        Assert.Equal(savedTerritory.OwnerId, restoredTerritory.OwnerId);
        Assert.Equal(savedTerritory.IncomeSources, restoredTerritory.IncomeSources);
        Assert.Equal(state.IncomeSources, restored.IncomeSources);
        Assert.Equal(state.Balances, restored.Balances);
        Assert.Equal(state.RemainingTime, restored.RemainingTime);
    }

    [Fact]
    public void Save_command_captures_current_game_and_remaining_match_time()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        Advance(feature, 4);

        var ship = feature.Gameplay.CreateShip("m1", "p1", 1, 2, 1, feature.Rules);
        ship.Ammo = 3;
        ship.Cooldown = 2;
        var projectile = feature.Gameplay.CreateProjectile("m1", "p2", 4, 5, 2, 0, 25, 7);
        feature.Gameplay.GetTerritory("m1", "t-0-0").OwnerId = "p2";
        feature.Gameplay.GetIncomeSource("m1", "s-0-0").OwnerId = "p2";
        feature.Gameplay.GetAccount("m1", "p1").Balance = new SpaceBattle.Lib.Values.Money(450);

        new SaveMatchSnapshotCommand(match, feature.Context).Execute();

        var snapshot = feature.Snapshots.Get("m1");
        Assert.Equal(4, snapshot.Tick);
        Assert.Equal(ship.Id, Assert.Single(snapshot.Ships).Id);
        Assert.Equal(projectile.Id, Assert.Single(snapshot.Projectiles).Id);
        Assert.Equal("p2", snapshot.Territories.Single(item => item.Id == "t-0-0").OwnerId);
        Assert.Equal("p2", snapshot.IncomeSources.Single(item => item.Id == "s-0-0").OwnerId);
        Assert.Equal(450, snapshot.Balances.Single(item => item.PlayerId == "p1").Balance);
        Assert.Equal(GameRules.Default.MatchDuration - TimeSpan.FromSeconds(4), snapshot.RemainingTime);
    }

    [Fact]
    public void Snapshot_is_saved_periodically_after_field_preparation()
    {
        var feature = new GameplayFeature(new GameRules
        {
            SnapshotInterval = TimeSpan.FromMilliseconds(2500),
            MatchDuration = TimeSpan.FromMinutes(2)
        });
        feature.StartMatch("m1", "p1", "p2");

        Advance(feature, 2);
        feature.Match.Scheduler.Advance(TimeSpan.FromMilliseconds(500));

        Assert.Equal(2, feature.Snapshots.Get("m1").Tick);
        Assert.Equal(4, feature.Match.Scheduler.Pending);
    }

    [Fact]
    public void Restore_command_restores_game_state_and_resumes_timers()
    {
        var feature = new GameplayFeature(new GameRules
        {
            MatchDuration = TimeSpan.FromMinutes(2),
            SnapshotInterval = TimeSpan.FromMinutes(1)
        });
        var match = feature.StartMatch("m1", "p1", "p2");
        Advance(feature, 4);

        var ship = feature.Gameplay.CreateShip("m1", "p1", 1, 2, 1, feature.Rules);
        ship.Ammo = 3;
        ship.Hp = 75;
        ship.Cooldown = 2;
        ship.Destroyed = true;
        var projectile = feature.Gameplay.CreateProjectile("m1", "p2", 4, 5, 2, 0, 25, 7);
        feature.Gameplay.GetTerritory("m1", "t-0-0").OwnerId = "p2";
        feature.Gameplay.GetIncomeSource("m1", "s-0-0").OwnerId = "p2";
        feature.Gameplay.GetAccount("m1", "p1").Balance = new SpaceBattle.Lib.Values.Money(450);
        new SaveMatchSnapshotCommand(match, feature.Context).Execute();
        var snapshot = feature.Snapshots.Get("m1");
        var restoredGameplay = new InMemoryGameplayStore();
        var restoredContext = new GameplayContext(
            restoredGameplay,
            feature.Match.Store,
            feature.Match.Timer,
            feature.Match.Bus,
            feature.Match.Commands,
            feature.Rules,
            feature.Snapshots);

        new RestoreMatchSnapshotCommand(match, restoredContext).Execute();

        var restoredShip = Assert.Single(restoredGameplay.GetShips("m1"));
        Assert.Equal(ship.X, restoredShip.X);
        Assert.Equal("p1", restoredShip.OwnerId);
        Assert.Equal(2, restoredShip.Y);
        Assert.Equal(1, restoredShip.Heading);
        Assert.Equal(75, restoredShip.Hp);
        Assert.Equal(3, restoredShip.Ammo);
        Assert.Equal(2, restoredShip.Cooldown);
        Assert.True(restoredShip.Destroyed);

        var restoredProjectile = Assert.Single(restoredGameplay.GetProjectiles("m1"));
        Assert.Equal(projectile.Id, restoredProjectile.Id);
        Assert.Equal("p2", restoredProjectile.OwnerId);
        Assert.Equal(4, restoredProjectile.X);
        Assert.Equal(5, restoredProjectile.Y);
        Assert.Equal(2, restoredProjectile.Dx);
        Assert.Equal(0, restoredProjectile.Dy);
        Assert.Equal(25, restoredProjectile.Damage);
        Assert.Equal(7, restoredProjectile.Ttl);
        Assert.Equal("p2", restoredGameplay.GetTerritory("m1", "t-0-0").OwnerId);
        Assert.Equal("p2", restoredGameplay.GetIncomeSource("m1", "s-0-0").OwnerId);
        Assert.Equal(450, restoredGameplay.GetAccount("m1", "p1").Balance.Amount);
        Assert.Equal(snapshot.Tick, restoredGameplay.GetTick("m1"));
        Assert.Equal(snapshot.RemainingTime, feature.Match.Timer.GetRemainingTime(GameplayTimerKeys.MatchEnd("m1")));

        feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(snapshot.Tick + 1, restoredGameplay.GetTick("m1"));
    }

    private static void Advance(GameplayFeature feature, int seconds)
    {
        for (var second = 0; second < seconds; second++)
            feature.Match.Scheduler.Advance(TimeSpan.FromSeconds(1));
    }
}
