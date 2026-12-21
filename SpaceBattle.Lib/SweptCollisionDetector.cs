namespace SpaceBattle.Lib;

public class SweptCollisionDetector : ICollisionDetector
{
    private readonly IShapeProvider _shapes;

    public SweptCollisionDetector(IShapeProvider shapes)
    {
        _shapes = shapes;
    }

    public bool Collides(ICollidable a, ICollidable b)
    {
        CollisionDimensions.RequireTwoDimensional(a, nameof(a));
        CollisionDimensions.RequireTwoDimensional(b, nameof(b));

        var cellsA = _shapes.GetShape(a.GetShapeId()).Cells;
        var cellsB = _shapes.GetShape(b.GetShapeId()).Cells;

        float dvX = a.GetVelocity()[0] - b.GetVelocity()[0];
        float dvY = a.GetVelocity()[1] - b.GetVelocity()[1];

        foreach (var cellA in cellsA)
        {
            float sx = a.GetPosition()[0] + cellA.X;
            float sy = a.GetPosition()[1] + cellA.Y;

            foreach (var cellB in cellsB)
            {
                int cx = b.GetPosition()[0] + cellB.X;
                int cy = b.GetPosition()[1] + cellB.Y;

                if (SegmentHitsCell(sx, sy, sx + dvX, sy + dvY, cx, cy))
                    return true;
            }
        }

        return false;
    }

    internal static bool SegmentHitsCell(float sx, float sy, float ex, float ey, int cx, int cy)
    {
        var x = AxisInterval(sx, ex, cx, cx + 1);
        var y = AxisInterval(sy, ey, cy, cy + 1);
        var time = Intersect(Intersect(new Interval(0, 1, true, true, false), x), y);
        return !time.IsEmpty;
    }

    private static Interval AxisInterval(float start, float end, float min, float max)
    {
        var delta = end - start;

        if (MathF.Abs(delta) < 1e-6f)
        {
            return start >= min && start < max
                ? new Interval(float.NegativeInfinity, float.PositiveInfinity, true, true, false)
                : Interval.Empty;
        }

        if (delta > 0)
            return new Interval((min - start) / delta, (max - start) / delta, true, false, false);

        return new Interval((max - start) / delta, (min - start) / delta, false, true, false);
    }

    private static Interval Intersect(Interval a, Interval b)
    {
        if (a.IsEmpty || b.IsEmpty)
            return Interval.Empty;

        float lower;
        bool lowerInclusive;

        if (a.Lower > b.Lower)
        {
            lower = a.Lower;
            lowerInclusive = a.LowerInclusive;
        }
        else if (b.Lower > a.Lower)
        {
            lower = b.Lower;
            lowerInclusive = b.LowerInclusive;
        }
        else
        {
            lower = a.Lower;
            lowerInclusive = a.LowerInclusive && b.LowerInclusive;
        }

        float upper;
        bool upperInclusive;

        if (a.Upper < b.Upper)
        {
            upper = a.Upper;
            upperInclusive = a.UpperInclusive;
        }
        else if (b.Upper < a.Upper)
        {
            upper = b.Upper;
            upperInclusive = b.UpperInclusive;
        }
        else
        {
            upper = a.Upper;
            upperInclusive = a.UpperInclusive && b.UpperInclusive;
        }

        if (lower < upper || (lower == upper && lowerInclusive && upperInclusive))
            return new Interval(lower, upper, lowerInclusive, upperInclusive, false);

        return Interval.Empty;
    }

    private readonly record struct Interval(
        float Lower,
        float Upper,
        bool LowerInclusive,
        bool UpperInclusive,
        bool IsEmpty)
    {
        public static Interval Empty { get; } = new(0, 0, false, false, true);
    }
}
