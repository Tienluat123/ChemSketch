namespace ChemSketch.Domain.Geometry;

public static class RotationGeometry
{
    // Positive angles turn clockwise because document Y increases downward.
    public static Point2D[] Rotate(IReadOnlyList<Point2D> positions, double degrees)
    {
        if (!double.IsFinite(degrees) || positions.Count == 0
            || positions.Any(position => !double.IsFinite(position.X) || !double.IsFinite(position.Y)))
        {
            throw new ArgumentException("Rotation requires finite coordinates and an angle.");
        }

        var center = new Point2D(positions.Average(position => position.X), positions.Average(position => position.Y));
        var radians = degrees % 360 * Math.PI / 180;
        var cosine = Math.Cos(radians);
        var sine = Math.Sin(radians);
        var rotated = positions.Select(position =>
        {
            var relativeX = position.X - center.X;
            var relativeY = position.Y - center.Y;
            return new Point2D(center.X + relativeX * cosine - relativeY * sine,
                center.Y + relativeX * sine + relativeY * cosine);
        }).ToArray();

        if (rotated.Any(position => !double.IsFinite(position.X) || !double.IsFinite(position.Y)))
        {
            throw new ArgumentException("The rotated coordinates are out of range.");
        }

        return rotated;
    }
}
