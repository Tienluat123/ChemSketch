using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Domain.Geometry;

/// <summary>Two projected chair conformers share atom order; face is preserved during ring inversion.</summary>
public static class ChairGeometry
{
    private const double Tilt = 70 * Math.PI / 180;
    public static bool IsChair(RingTemplate template) => template is RingTemplate.Chair or RingTemplate.ChairFlipped;
    public static Point2D[] Vertices(bool flipped) => Enumerable.Range(0, 6).Select(index =>
    {
        var angle = Math.PI + index * Math.Tau / 6;
        var sign = ((index % 2 == 0) != flipped) ? -1 : 1;
        return new Point2D(108 * Math.Cos(angle), 72 * Math.Sin(angle) * Math.Cos(Tilt) - sign * 72 / Math.Sqrt(32) * Math.Sin(Tilt));
    }).ToArray();

    public static RingFace AxialFace(RingTemplate template, int index) => ((index % 2 == 0) != (template == RingTemplate.ChairFlipped)) ? RingFace.Down : RingFace.Up;
    public static Point2D SubstituentVector(RingTemplate template, int index, RingFace face)
    {
        var sign = face == RingFace.Up ? 1 : -1;
        if (AxialFace(template, index) == face)
            return new(0, -sign * 72);
        var angle = Math.PI + index * Math.Tau / 6;
        var dx = Math.Cos(angle) * Math.Sqrt(8d / 9);
        var dy = Math.Sin(angle) * Math.Sqrt(8d / 9) * Math.Cos(Tilt) - sign / 3d * Math.Sin(Tilt);
        var length = Math.Sqrt(dx * dx + dy * dy);
        return new(dx / length * 72, dy / length * 72);
    }
}
