namespace ChemSketch.Domain.Geometry;

public static class RingGeometry
{
    public const int MinimumSize = 3;
    public const int MaximumSize = 24;
    public const int DefaultSize = 6;
    private const double SideLength = 72;

    public static void ValidateSize(int ringSize)
    {
        if (ringSize < MinimumSize || ringSize > MaximumSize)
        {
            throw new ArgumentOutOfRangeException(nameof(ringSize), "Choose a ring size from 3 to 24.");
        }
    }

    public static Point2D[] CreateVerticesOnAtom(
        Point2D anchor,
        Point2D directionPoint,
        int ringSize = DefaultSize)
    {
        ValidateSize(ringSize);
        if (!double.IsFinite(anchor.X) || !double.IsFinite(anchor.Y)
            || !double.IsFinite(directionPoint.X) || !double.IsFinite(directionPoint.Y))
        {
            throw new ArgumentException("The atom and direction point must have finite coordinates.");
        }

        var deltaX = directionPoint.X - anchor.X;
        var deltaY = directionPoint.Y - anchor.Y;
        var directionAngle = deltaX == 0 && deltaY == 0 ? 0 : Math.Atan2(deltaY, deltaX);
        var radius = GetRadius(ringSize);
        var center = new Point2D(
            anchor.X + radius * Math.Cos(directionAngle),
            anchor.Y + radius * Math.Sin(directionAngle));
        var vertices = new Point2D[ringSize];
        vertices[0] = anchor;
        for (var vertexIndex = 1; vertexIndex < ringSize; vertexIndex++)
        {
            var angle = directionAngle + Math.PI + vertexIndex * Math.Tau / ringSize;
            vertices[vertexIndex] = new Point2D(
                center.X + radius * Math.Cos(angle),
                center.Y + radius * Math.Sin(angle));
        }

        return vertices;
    }

    public static Point2D[] CreateVerticesOnBond(
        Point2D start,
        Point2D end,
        Point2D sidePoint,
        int ringSize = DefaultSize)
    {
        ValidateSize(ringSize);
        if (!double.IsFinite(start.X) || !double.IsFinite(start.Y)
            || !double.IsFinite(end.X) || !double.IsFinite(end.Y)
            || !double.IsFinite(sidePoint.X) || !double.IsFinite(sidePoint.Y))
        {
            throw new ArgumentException("The bond endpoints and side point must have finite coordinates.");
        }

        var deltaX = end.X - start.X;
        var deltaY = end.Y - start.Y;
        var lengthSquared = deltaX * deltaX + deltaY * deltaY;
        if (!double.IsFinite(lengthSquared) || lengthSquared < 0.000001)
        {
            throw new ArgumentException("Choose a bond with two distinct positions.");
        }

        var crossProduct = deltaX * (sidePoint.Y - start.Y) - deltaY * (sidePoint.X - start.X);
        var turnAngle = Math.Tau / ringSize * (crossProduct >= 0 ? 1 : -1);
        var cosine = Math.Cos(turnAngle);
        var sine = Math.Sin(turnAngle);
        var vertices = new Point2D[ringSize];
        vertices[0] = start;
        vertices[1] = end;
        for (var vertexIndex = 2; vertexIndex < ringSize; vertexIndex++)
        {
            // Turn each edge toward the cursor's side of the shared bond.
            var nextDeltaX = deltaX * cosine - deltaY * sine;
            var nextDeltaY = deltaX * sine + deltaY * cosine;
            deltaX = nextDeltaX;
            deltaY = nextDeltaY;
            var previous = vertices[vertexIndex - 1];
            vertices[vertexIndex] = new Point2D(previous.X + deltaX, previous.Y + deltaY);
        }

        return vertices;
    }

    public static Point2D[] CreateVertices(Point2D center, int ringSize = DefaultSize)
    {
        ValidateSize(ringSize);
        if (!double.IsFinite(center.X) || !double.IsFinite(center.Y))
        {
            throw new ArgumentOutOfRangeException(nameof(center), "The ring center must have finite coordinates.");
        }

        // Derive the radius from the side length so all ring sizes use equally long bonds.
        var radius = GetRadius(ringSize);
        var vertices = new Point2D[ringSize];
        for (var vertexIndex = 0; vertexIndex < ringSize; vertexIndex++)
        {
            var angle = vertexIndex * Math.Tau / ringSize;
            vertices[vertexIndex] = new Point2D(
                center.X + radius * Math.Cos(angle),
                center.Y + radius * Math.Sin(angle));
        }

        return vertices;
    }

    private static double GetRadius(int ringSize) => SideLength / (2 * Math.Sin(Math.PI / ringSize));
}
