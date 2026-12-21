using Moq;
using SpaceBattle.Lib;

namespace SpaceBattle.Tests;

public class CollisionContractTests
{
    private static Mock<ICollidable> MakeCollidable(string shapeId, int x, int y, int vx, int vy)
    {
        var mock = new Mock<ICollidable>();
        mock.Setup(c => c.GetShapeId()).Returns(shapeId);
        mock.Setup(c => c.GetPosition()).Returns(new Vector(x, y));
        mock.Setup(c => c.GetVelocity()).Returns(new Vector(vx, vy));
        return mock;
    }

    private static (CollisionDetector Map, SweptCollisionDetector Swept) MakeDetectors()
    {
        var shapeA = new ShapeFootprint("A", [(0, 0)]);
        var shapeB = new ShapeFootprint("B", [(0, 0)]);
        var map = new CollisionMap();
        new PrepareCollisionDataCommand(shapeA, shapeB, map, maxVelocity: 10).Execute();

        var provider = new ShapeProvider();
        provider.Register(shapeA);
        provider.Register(shapeB);

        return (new CollisionDetector(map), new SweptCollisionDetector(provider));
    }

    [Theory]
    [InlineData(0, 0, -1, 0, 1, 0, 1, 0, false)]
    [InlineData(0, 0, 1, 0, 1, 0, -1, 0, true)]
    [InlineData(0, 0, 0, 0, 1, 0, 0, 0, false)]
    [InlineData(5, 5, 0, 0, 5, 5, 0, 0, true)]
    [InlineData(0, 0, 3, 0, 10, 0, -3, 0, false)]
    [InlineData(0, 0, 5, 0, 10, 0, -5, 0, true)]
    [InlineData(0, 0, 10, 0, 5, 0, 0, 0, true)]
    public void Both_detectors_agree_and_are_symmetric(
        int aX, int aY, int aVx, int aVy,
        int bX, int bY, int bVx, int bVy,
        bool expected)
    {
        var (map, swept) = MakeDetectors();
        var a = MakeCollidable("A", aX, aY, aVx, aVy).Object;
        var b = MakeCollidable("B", bX, bY, bVx, bVy).Object;

        Assert.Equal(expected, swept.Collides(a, b));
        Assert.Equal(expected, swept.Collides(b, a));
        Assert.Equal(expected, map.Collides(a, b));
        Assert.Equal(expected, map.Collides(b, a));
    }

    [Fact]
    public void Detectors_reject_non_two_dimensional_vectors()
    {
        var (map, swept) = MakeDetectors();
        var valid = MakeCollidable("A", 0, 0, 0, 0);
        var wrong = new Mock<ICollidable>();
        wrong.Setup(c => c.GetShapeId()).Returns("A");
        wrong.Setup(c => c.GetPosition()).Returns(new Vector(1, 2, 3));
        wrong.Setup(c => c.GetVelocity()).Returns(new Vector(0, 0));

        Assert.Throws<ArgumentException>(() => map.Collides(valid.Object, wrong.Object));
        Assert.Throws<ArgumentException>(() => swept.Collides(valid.Object, wrong.Object));

        wrong.Setup(c => c.GetPosition()).Returns(new Vector(1, 2));
        wrong.Setup(c => c.GetVelocity()).Returns(new Vector(0, 0, 0));

        Assert.Throws<ArgumentException>(() => map.Collides(valid.Object, wrong.Object));
        Assert.Throws<ArgumentException>(() => swept.Collides(valid.Object, wrong.Object));
    }
}
