namespace ChemSketch.Domain.Geometry;

/// <summary>Shared curve for drawing, picking, bounds and the midpoint handle.</summary>
public readonly record struct QuadraticCurve(Point2D Start, Point2D Control, Point2D End)
{
    public Point2D At(double t) => new(
        (1 - t) * (1 - t) * Start.X + 2 * (1 - t) * t * Control.X + t * t * End.X,
        (1 - t) * (1 - t) * Start.Y + 2 * (1 - t) * t * Control.Y + t * t * End.Y);
    public Point2D Tangent(double t) => new(
        2 * ((1 - t) * (Control.X - Start.X) + t * (End.X - Control.X)),
        2 * ((1 - t) * (Control.Y - Start.Y) + t * (End.Y - Control.Y)));
    public DrawingBox Bounds()
    {
        var points = new List<Point2D>
        {
            Start,
            End
        };
        foreach (var axis in new[]
        {
            (Start.X, Control.X, End.X),
            (Start.Y, Control.Y, End.Y)
        }

        )
        {
            var denominator = axis.Item1 - 2 * axis.Item2 + axis.Item3;
            if (Math.Abs(denominator) < 1e-9)
                continue;
            var t = (axis.Item1 - axis.Item2) / denominator;
            if (t > 0 && t < 1)
                points.Add(At(t));
        }

        var left = points.Min(point => point.X);
        var top = points.Min(point => point.Y);
        return new(left, top, points.Max(point => point.X) - left, points.Max(point => point.Y) - top);
    }

    public bool Hit(Point2D point, double tolerance)
    {
        var previous = Start;
        for (var step = 1; step <= 64; step++)
        {
            var next = At(step / 64d);
            var dx = next.X - previous.X;
            var dy = next.Y - previous.Y;
            var squared = dx * dx + dy * dy;
            var t = squared < 1e-12 ? 0 : Math.Clamp(((point.X - previous.X) * dx + (point.Y - previous.Y) * dy) / squared, 0, 1);
            if (Math.Pow(point.X - previous.X - t * dx, 2) + Math.Pow(point.Y - previous.Y - t * dy, 2) <= tolerance * tolerance)
                return true;
            previous = next;
        }

        return false;
    }
}
