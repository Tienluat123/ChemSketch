using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Domain.Geometry;

public static class RingConformationGeometry
{
    // Ordered 2D schematics following CCDC's Conformations of Rings teaching diagrams.
    // These are drawing templates, not optimized 3D coordinates or a conformation solver.
    public static Point2D[] Create(RingTemplate template)
    {
        Point2D[] vertices = template switch
        {
            RingTemplate.Envelope5 => [new(0, -56), new(80, -8), new(48, 28), new(-48, 28), new(-80, -8)],
            RingTemplate.TwistChair7 => [new(-80, -18), new(-16, 6), new(42, -18), new(100, 8),
                new(38, 54), new(-40, 30), new(-116, 52)],
            RingTemplate.BoatChair8 => [new(-130, -24), new(-62, -56), new(-14, 18), new(64, 18),
                new(130, -12), new(100, 48), new(-24, 48), new(-54, -20)],
            RingTemplate.Crown8 => [new(-108, -12), new(-46, 4), new(0, -42), new(46, 4),
                new(108, -12), new(76, 42), new(0, 12), new(-76, 42)],
            _ => throw new ArgumentOutOfRangeException(nameof(template))
        };

        var center = new Point2D(vertices.Average(point => point.X), vertices.Average(point => point.Y));
        var perimeter = vertices.Select((point, index) =>
        {
            var next = vertices[(index + 1) % vertices.Length];
            return Math.Sqrt(Math.Pow(next.X - point.X, 2) + Math.Pow(next.Y - point.Y, 2));
        }).Sum();
        var scale = 72 * vertices.Length / perimeter;
        return vertices.Select(point => new Point2D((point.X - center.X) * scale, (point.Y - center.Y) * scale)).ToArray();
    }
}
