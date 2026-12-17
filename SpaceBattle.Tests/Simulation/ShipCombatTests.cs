using SpaceBattle.Lib;
using SpaceBattle.Lib.Configuration;
using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Simulation;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Tests.Simulation;

public class ShipCombatTests
{
    [Fact]
    public void Buy_with_funds_withdraws_money_and_spawns_ship()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var p1 = feature.Gameplay.GetAccount("m1", "p1");

        feature.Context.Factory.Create("Commands.BuyShipCommand", match, p1, feature.Context).Execute();

        Assert.Equal(new Money(200), p1.Balance);
        var ship = Assert.Single(feature.Gameplay.GetShips("m1"));
        Assert.Equal("p1", ship.OwnerId);
        Assert.Equal(0, ship.X);
        Assert.Equal(0, ship.Y);
        Assert.Equal(0, ship.Heading);
        Assert.Equal(100, ship.Hp);
        Assert.Equal(5, ship.Ammo);
        Assert.Equal(0, ship.Cooldown);
        Assert.False(ship.Destroyed);
        Assert.Equal("ship-1", ship.Id);
        Assert.Contains("ship-1", feature.Gameplay.GetField("m1").Ships);
    }

    [Fact]
    public void Buy_without_funds_is_rejected()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var p1 = feature.Gameplay.GetAccount("m1", "p1");
        p1.Balance = new Money(0);
        var events = new RecordingHandler();
        feature.Bus.Subscribe<PurchaseRejected>(events);

        feature.Context.Factory.Create("Commands.BuyShipCommand", match, p1, feature.Context).Execute();

        Assert.Equal(new Money(0), p1.Balance);
        Assert.Empty(feature.Gameplay.GetShips("m1"));
        Assert.Equal("Not enough funds", Assert.IsType<PurchaseRejected>(Assert.Single(events.Events)).Reason);
    }

    [Fact]
    public void Buy_guards_are_enforced()
    {
        var feature = new GameplayFeature();
        var pending = feature.Match.CreateMatch("m1", "p1", "p2");
        var own = new Account("p1", new Money(300));

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.BuyShipCommand", pending, own, feature.Context)
            .Execute());

        var feature2 = new GameplayFeature();
        var started = feature2.StartMatch("m1", "p1", "p2");
        var foreign = new Account("p1", new Money(300));

        Assert.Throws<InvalidOperationException>(() => feature2.Context.Factory
            .Create("Commands.BuyShipCommand", started, foreign, feature2.Context)
            .Execute());
    }

    [Fact]
    public void Spawn_without_territory_throws()
    {
        var feature = new GameplayFeature(new GameRules { FieldWidth = 1, FieldHeight = 1 });
        var match = feature.StartMatch("m1", "p1", "p2");
        var p2 = feature.Gameplay.GetAccount("m1", "p2");

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.SpawnShipCommand", match, p2, feature.Context)
            .Execute());
    }

    [Fact]
    public void Spawn_guards_are_enforced()
    {
        var feature = new GameplayFeature();
        var pending = feature.Match.CreateMatch("m1", "p1", "p2");
        var own = new Account("p1", new Money(300));

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.SpawnShipCommand", pending, own, feature.Context)
            .Execute());

        var feature2 = new GameplayFeature();
        var started = feature2.StartMatch("m1", "p1", "p2");
        var foreign = new Account("p1", new Money(300));

        Assert.Throws<InvalidOperationException>(() => feature2.Context.Factory
            .Create("Commands.SpawnShipCommand", started, foreign, feature2.Context)
            .Execute());
    }

    [Fact]
    public void Turn_ship_changes_heading()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var ship = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature.Rules);

        feature.Context.Factory.Create("Commands.TurnShipCommand", match, ship, new Heading(3), feature.Context).Execute();

        Assert.Equal(3, ship.Heading);
    }

    [Fact]
    public void Turn_guards_and_destroyed_ship_are_handled()
    {
        var feature = new GameplayFeature();
        var pending = feature.Match.CreateMatch("m1", "p1", "p2");
        var loose = new Ship("ship-1", "p1", 0, 0, 1, 100, 5);

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.TurnShipCommand", pending, loose, new Heading(2), feature.Context)
            .Execute());

        var feature2 = new GameplayFeature();
        var started = feature2.StartMatch("m1", "p1", "p2");
        var stored = feature2.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature2.Rules);
        var foreign = new Ship("ship-1", "p1", 0, 0, 1, 100, 5);

        Assert.Throws<InvalidOperationException>(() => feature2.Context.Factory
            .Create("Commands.TurnShipCommand", started, foreign, new Heading(2), feature2.Context)
            .Execute());

        stored.Destroyed = true;
        feature2.Context.Factory.Create("Commands.TurnShipCommand", started, stored, new Heading(2), feature2.Context).Execute();
        Assert.Equal(1, stored.Heading);
    }

    [Fact]
    public void Fire_spawns_projectile_and_uses_ammo_and_cooldown()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var ship = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature.Rules);

        feature.Context.Factory.Create("Commands.FireCommand", match, ship, feature.Context).Execute();

        Assert.Equal(4, ship.Ammo);
        Assert.Equal(3, ship.Cooldown);
        var projectile = Assert.Single(feature.Gameplay.GetProjectiles("m1"));
        Assert.Equal("projectile-1", projectile.Id);
        Assert.Equal("p1", projectile.OwnerId);
        Assert.Equal(0, projectile.X);
        Assert.Equal(0, projectile.Y);
        Assert.Equal(2, projectile.Dx);
        Assert.Equal(0, projectile.Dy);
        Assert.Equal(25, projectile.Damage);
        Assert.Equal(10, projectile.Ttl);
    }

    [Fact]
    public void Fire_is_rejected_with_reasons()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var ship = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature.Rules);
        var events = new RecordingHandler();
        feature.Bus.Subscribe<ShotRejected>(events);

        feature.Context.Factory.Create("Commands.FireCommand", match, ship, feature.Context).Execute();
        feature.Context.Factory.Create("Commands.FireCommand", match, ship, feature.Context).Execute();
        ship.Ammo = 0;
        feature.Context.Factory.Create("Commands.FireCommand", match, ship, feature.Context).Execute();
        ship.Destroyed = true;
        feature.Context.Factory.Create("Commands.FireCommand", match, ship, feature.Context).Execute();

        var reasons = events.Events.OfType<ShotRejected>().Select(rejection => rejection.Reason).ToList();
        Assert.Equal(new[] { "Weapon is cooling down", "No ammo", "Ship is destroyed" }, reasons);
        Assert.Single(feature.Gameplay.GetProjectiles("m1"));
    }

    [Fact]
    public void Fire_guards_are_enforced()
    {
        var feature = new GameplayFeature();
        var pending = feature.Match.CreateMatch("m1", "p1", "p2");
        var loose = new Ship("ship-1", "p1", 0, 0, 1, 100, 5);

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.FireCommand", pending, loose, feature.Context)
            .Execute());

        var feature2 = new GameplayFeature();
        var started = feature2.StartMatch("m1", "p1", "p2");
        feature2.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature2.Rules);
        var foreign = new Ship("ship-1", "p1", 0, 0, 1, 100, 5);

        Assert.Throws<InvalidOperationException>(() => feature2.Context.Factory
            .Create("Commands.FireCommand", started, foreign, feature2.Context)
            .Execute());
    }

    [Fact]
    public void Ships_move_and_cooldown_decrements()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var ship = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature.Rules);
        ship.Cooldown = 2;
        var events = new RecordingHandler();
        feature.Bus.Subscribe<ShipMoved>(events);

        Tick(feature, match);

        Assert.Equal(1, ship.X);
        Assert.Equal(0, ship.Y);
        Assert.Equal(1, ship.Cooldown);
        Assert.Equal(1, Assert.Single(events.Events.OfType<ShipMoved>()).X);
    }

    [Fact]
    public void Ship_stops_at_border()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var ship = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 3, feature.Rules);
        var events = new RecordingHandler();
        feature.Bus.Subscribe<ShipReachedBorder>(events);

        Tick(feature, match);

        Assert.Equal(0, ship.X);
        Assert.Equal(0, ship.Y);
        Assert.Single(events.Events.OfType<ShipReachedBorder>());
    }

    [Fact]
    public void Same_owner_ship_blocks_cell()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var front = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature.Rules);
        var behind = feature.Gameplay.CreateShip("m1", "p1", 1, 0, 1, feature.Rules);

        Tick(feature, match);

        Assert.Equal(0, front.X);
        Assert.Equal(2, behind.X);
    }

    [Fact]
    public void Foreign_ships_collide_once_and_take_damage()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var first = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature.Rules);
        var second = feature.Gameplay.CreateShip("m1", "p2", 1, 0, 3, feature.Rules);
        var events = new RecordingHandler();
        feature.Bus.Subscribe<ShipsCollided>(events);

        Tick(feature, match);

        Assert.Equal(0, first.X);
        Assert.Equal(1, second.X);
        Assert.Equal(90, first.Hp);
        Assert.Equal(90, second.Hp);
        Assert.Single(events.Events.OfType<ShipsCollided>());
    }

    [Fact]
    public void Projectile_hits_enemy_ship()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var shooter = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature.Rules);
        var target = feature.Gameplay.CreateShip("m1", "p2", 2, 0, 0, feature.Rules);
        feature.Context.Factory.Create("Commands.FireCommand", match, shooter, feature.Context).Execute();

        Tick(feature, match);

        Assert.Equal(75, target.Hp);
        Assert.Equal(1, shooter.X);
        Assert.Empty(feature.Gameplay.GetProjectiles("m1"));
    }

    [Fact]
    public void Projectiles_expire_at_border_or_when_ttl_ends()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var borderShooter = feature.Gameplay.CreateShip("m1", "p1", 9, 0, 1, feature.Rules);
        feature.Context.Factory.Create("Commands.FireCommand", match, borderShooter, feature.Context).Execute();
        Tick(feature, match);
        Assert.Empty(feature.Gameplay.GetProjectiles("m1"));

        var feature2 = new GameplayFeature();
        var match2 = feature2.StartMatch("m1", "p1", "p2");
        var ttlShooter = feature2.Gameplay.CreateShip("m1", "p1", 0, 0, 1, feature2.Rules);
        feature2.Context.Factory.Create("Commands.FireCommand", match2, ttlShooter, feature2.Context).Execute();
        feature2.Gameplay.GetProjectile("m1", "projectile-1").Ttl = 1;

        Tick(feature2, match2);

        Assert.Empty(feature2.Gameplay.GetProjectiles("m1"));
    }

    [Fact]
    public void Tick_before_start_does_nothing()
    {
        var feature = new GameplayFeature();
        var match = feature.Match.CreateMatch("m1", "p1", "p2");

        feature.Context.Factory.Create("Commands.TickCommand", match, feature.Context).Execute();

        Assert.Equal(1, feature.Match.Scheduler.Pending);
    }

    [Fact]
    public void Damage_reduces_hp_and_destroyed_ship_is_removed()
    {
        var feature = new GameplayFeature();
        var match = feature.StartMatch("m1", "p1", "p2");
        var ship = feature.Gameplay.CreateShip("m1", "p1", 0, 0, 0, feature.Rules);

        feature.Context.Factory.Create("Commands.ApplyDamageCommand", match, ship, new Damage(30), feature.Context).Execute();
        Assert.Equal(70, ship.Hp);

        ship.Hp = 10;
        feature.Context.Factory.Create("Commands.ApplyDamageCommand", match, ship, new Damage(25), feature.Context).Execute();

        Assert.True(ship.Destroyed);
        Assert.Empty(feature.Gameplay.GetShips("m1"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetShip("m1", "ship-1"));
    }

    [Fact]
    public void Damage_and_destroy_guards_are_enforced()
    {
        var feature = new GameplayFeature();
        var pending = feature.Match.CreateMatch("m1", "p1", "p2");
        var loose = new Ship("ship-1", "p1", 0, 0, 0, 100, 5);

        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.ApplyDamageCommand", pending, loose, new Damage(10), feature.Context)
            .Execute());
        Assert.Throws<InvalidOperationException>(() => feature.Context.Factory
            .Create("Commands.DestroyShipCommand", pending, loose, feature.Context)
            .Execute());

        var feature2 = new GameplayFeature();
        var started = feature2.StartMatch("m1", "p1", "p2");
        var stored = feature2.Gameplay.CreateShip("m1", "p1", 0, 0, 0, feature2.Rules);
        var foreign = new Ship("ship-1", "p1", 0, 0, 0, 100, 5);

        Assert.Throws<InvalidOperationException>(() => feature2.Context.Factory
            .Create("Commands.ApplyDamageCommand", started, foreign, new Damage(10), feature2.Context)
            .Execute());
        Assert.Throws<InvalidOperationException>(() => feature2.Context.Factory
            .Create("Commands.DestroyShipCommand", started, foreign, feature2.Context)
            .Execute());

        stored.Destroyed = true;
        feature2.Context.Factory.Create("Commands.ApplyDamageCommand", started, stored, new Damage(10), feature2.Context).Execute();
        feature2.Context.Factory.Create("Commands.DestroyShipCommand", started, stored, feature2.Context).Execute();
        Assert.Equal(100, stored.Hp);
    }

    [Fact]
    public void Unknown_ship_and_projectile_lookups_throw()
    {
        var feature = new GameplayFeature();
        feature.StartMatch("m1", "p1", "p2");

        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetShip("m1", "ship-9"));
        Assert.Throws<KeyNotFoundException>(() => feature.Gameplay.GetProjectile("m1", "projectile-9"));
    }

    private static void Tick(GameplayFeature feature, IMatch match) =>
        feature.Context.Factory.Create("Commands.TickCommand", match, feature.Context).Execute();

    private sealed class RecordingHandler : IEventHandler
    {
        public List<IEvent> Events { get; } = new();

        public void Handle(IEvent domainEvent) => Events.Add(domainEvent);
    }
}
