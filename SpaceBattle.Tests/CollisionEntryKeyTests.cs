using SpaceBattle.Lib;

namespace SpaceBattle.Tests;

public class CollisionEntryKeyTests
{
    [Fact]
    public void Collision_table_finds_equivalent_keys_and_distinguishes_relative_motion()
    {
        var entries = new HashSet<CollisionEntry> { new("ship", "rock", -1, 2, 3, -4) };
        Assert.Contains(new CollisionEntry("ship", "rock", -1, 2, 3, -4), entries);
        Assert.DoesNotContain(new CollisionEntry("ship", "rock", -1, 2, 3, 4), entries);
    }
}
