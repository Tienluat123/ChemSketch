using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Domain.Geometry;

public static class RingTemplateGeometry
{
    public static void Validate(int size, RingTemplate template, double rotation)
    {
        RingGeometry.ValidateSize(size);
        if (!Enum.IsDefined(template) || !double.IsFinite(rotation))
            throw new ArgumentException("Choose a valid ring template and rotation.");
        if (RingTemplateCatalog.Get(template).Size is int required && size != required)
            throw new ArgumentException($"This template requires {required} ring vertices.");
    }

    public static Point2D[] Create(Point2D center, int size, RingTemplate template, double rotation = 0)
    {
        Validate(size, template, rotation);
        if (!double.IsFinite(center.X) || !double.IsFinite(center.Y))
            throw new ArgumentException("The ring center must be finite.");
        Point2D[] vertices = template switch
        {
            RingTemplate.Chair => ChairGeometry.Vertices(false),
            RingTemplate.ChairFlipped => ChairGeometry.Vertices(true),
            RingTemplate.Boat => [new(-108, -25), new(-54, -33), new(54, -33), new(108, -25), new(54, 33), new(-54, 33)],
            RingTemplate.TwistBoat => [new(-108, -10), new(-54, -42), new(54, -20), new(108, 10), new(54, 42), new(-54, 20)],
            RingTemplate.Envelope5 or RingTemplate.TwistChair7 or RingTemplate.BoatChair8 or RingTemplate.Crown8
                => RingConformationGeometry.Create(template),
            _ => RingGeometry.CreateVertices(new(0, 0), size)
        };
        return vertices.Select(position => RotateTranslate(position, rotation, center)).ToArray();
    }

    public static Point2D[] OnAtom(Point2D anchor, Point2D direction, int size, RingTemplate template, double rotation = 0)
    {
        Validate(size, template, rotation);
        if (template == RingTemplate.Polygon && rotation == 0)
            return RingGeometry.CreateVerticesOnAtom(anchor, direction, size);
        if (!double.IsFinite(anchor.X) || !double.IsFinite(anchor.Y) || !double.IsFinite(direction.X) || !double.IsFinite(direction.Y))
            throw new ArgumentException("The anchor and direction must be finite.");
        var vertices = Create(new(0, 0), size, template);
        var first = vertices[0];
        var angle = Math.Atan2(direction.Y - anchor.Y, direction.X - anchor.X) - Math.Atan2(-first.Y, -first.X) + rotation;
        return vertices.Select(position => RotateTranslate(new(position.X - first.X, position.Y - first.Y), angle, anchor)).ToArray();
    }

    public static Point2D[] OnBond(Point2D start, Point2D end, Point2D side, int size, RingTemplate template)
    {
        Validate(size, template, 0);
        if (!double.IsFinite(side.X) || !double.IsFinite(side.Y))
            throw new ArgumentException("The side point must be finite.");
        // A shared edge fixes orientation; the cursor selects the side of the edge.
        if (template is RingTemplate.Polygon or RingTemplate.Benzene or RingTemplate.Aromatic or RingTemplate.Norbornane)
            return RingGeometry.CreateVerticesOnBond(start, end, side, size);
        var vertices = Create(new(0, 0), size, template);
        var original = new Point2D(vertices[1].X - vertices[0].X, vertices[1].Y - vertices[0].Y);
        var target = new Point2D(end.X - start.X, end.Y - start.Y);
        var length = Math.Sqrt(target.X * target.X + target.Y * target.Y);
        if (!double.IsFinite(length) || length < .001)
            throw new ArgumentException("Choose a nonzero bond.");
        var scale = length / Math.Sqrt(original.X * original.X + original.Y * original.Y);
        var angle = Math.Atan2(target.Y, target.X) - Math.Atan2(original.Y, original.X);
        var mapped = vertices.Select(position => RotateTranslate(new((position.X - vertices[0].X) * scale, (position.Y - vertices[0].Y) * scale), angle, start)).ToArray();
        var cross = target.X * (side.Y - start.Y) - target.Y * (side.X - start.X);
        var center = new Point2D(mapped.Average(position => position.X), mapped.Average(position => position.Y));
        if ((target.X * (center.Y - start.Y) - target.Y * (center.X - start.X)) * cross < 0)
        {
            var squared = length * length;
            mapped = mapped.Select(position =>
            {
                var projection = ((position.X - start.X) * target.X + (position.Y - start.Y) * target.Y) / squared;
                return new Point2D(2 * (start.X + projection * target.X) - position.X, 2 * (start.Y + projection * target.Y) - position.Y);
            }).ToArray();
        }
        mapped[0] = start;
        mapped[1] = end;
        return mapped;
    }

    public static Point2D BridgePosition(IReadOnlyList<Point2D> vertices)
    {
        var start = vertices[0];
        var end = vertices[3];
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        return new((start.X + end.X) / 2 - dy / length * 28, (start.Y + end.Y) / 2 + dx / length * 28);
    }

    private static Point2D RotateTranslate(Point2D point, double angle, Point2D offset) => new(
        point.X * Math.Cos(angle) - point.Y * Math.Sin(angle) + offset.X,
        point.X * Math.Sin(angle) + point.Y * Math.Cos(angle) + offset.Y);
}
