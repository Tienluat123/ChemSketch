namespace ChemSketch.Domain.Geometry;

/// <summary>Least-squares translation, rotation and scale of the canonical ring onto the drawing.</summary>
public sealed record RingFrame(Point2D Center, double CosineScale, double SineScale)
{
    public Point2D Apply(Point2D position) => new(Center.X + position.X * CosineScale - position.Y * SineScale, Center.Y + position.X * SineScale + position.Y * CosineScale);
    public Point2D Vector(Point2D vector) => new(vector.X * CosineScale - vector.Y * SineScale, vector.X * SineScale + vector.Y * CosineScale);
    public static RingFrame Fit(IReadOnlyList<Point2D> canonical, IReadOnlyList<Point2D> actual)
    {
        var center = new Point2D(actual.Average(position => position.X), actual.Average(position => position.Y));
        double dot = 0, cross = 0, squared = 0;
        for (var index = 0; index < canonical.Count; index++)
        {
            var current = actual[index];
            var source = canonical[index];
            dot += source.X * (current.X - center.X) + source.Y * (current.Y - center.Y);
            cross += source.X * (current.Y - center.Y) - source.Y * (current.X - center.X);
            squared += source.X * source.X + source.Y * source.Y;
        }
        if (squared < .001 || dot * dot + cross * cross < .001)
            throw new ArgumentException("The chair has no usable geometry.");
        return new(center, dot / squared, cross / squared);
    }
}
