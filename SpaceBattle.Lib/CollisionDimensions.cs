namespace SpaceBattle.Lib;

internal static class CollisionDimensions
{
    public static void RequireTwoDimensional(ICollidable collidable, string paramName)
    {
        ArgumentNullException.ThrowIfNull(collidable, paramName);
        RequireTwoDimensional(collidable.GetPosition(), paramName);
        RequireTwoDimensional(collidable.GetVelocity(), paramName);
    }

    public static void RequireTwoDimensional(Vector? vector, string paramName)
    {
        if (vector is null)
            throw new ArgumentNullException(paramName);

        if (vector.Size != 2)
            throw new ArgumentException("Collision geometry requires exactly two coordinates.", paramName);
    }
}
