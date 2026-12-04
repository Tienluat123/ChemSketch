using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Layout;

public static class LayoutPlanner
{
    public static IReadOnlyList<LayoutMove> Create(IReadOnlyList<LayoutObject> objects, LayoutMode mode, double gap = 48)
    {
        if (!Enum.IsDefined(mode) || !double.IsFinite(gap) || gap < 0
            || objects.Any(item => !double.IsFinite(item.Bounds.X + item.Bounds.Y + item.Bounds.Width + item.Bounds.Height)
                || item.Bounds.Width < 0 || item.Bounds.Height < 0))
            throw new ArgumentException("Invalid layout bounds.");
        if (objects.Count < 2)
            return Array.Empty<LayoutMove>();
        var top = objects.Min(item => item.Bounds.Y);
        var bottom = objects.Max(item => item.Bounds.Bottom);
        var middle = (top + bottom) / 2;
        var ordered = (mode == LayoutMode.DistributeVertical ? objects.OrderBy(item => item.Bounds.Y) : objects.OrderBy(item => item.Bounds.X)).ToArray();
        var horizontal = mode != LayoutMode.DistributeVertical;
        var cursor = horizontal ? ordered[0].Bounds.X : ordered[0].Bounds.Y;
        if (mode is LayoutMode.DistributeHorizontal or LayoutMode.DistributeVertical)
        {
            var span = horizontal ? ordered.Max(item => item.Bounds.Right) - cursor : ordered.Max(item => item.Bounds.Bottom) - cursor;
            var occupied = ordered.Sum(item => horizontal ? item.Bounds.Width : item.Bounds.Height);
            gap = Math.Max(24, (span - occupied) / (ordered.Length - 1));
        }
        var result = new List<LayoutMove>();
        foreach (var item in ordered)
        {
            var dx = 0d;
            var dy = mode switch { LayoutMode.Top => top - item.Bounds.Y, LayoutMode.Middle or LayoutMode.ReactionRow => middle - item.Bounds.CenterY, LayoutMode.Bottom => bottom - item.Bounds.Bottom, _ => 0 };
            if (mode is LayoutMode.DistributeHorizontal or LayoutMode.ReactionRow)
            {
                dx = cursor - item.Bounds.X;
                cursor += item.Bounds.Width + gap;
            }
            else if (mode == LayoutMode.DistributeVertical)
            {
                dy = cursor - item.Bounds.Y;
                cursor += item.Bounds.Height + gap;
            }
            if (Math.Abs(dx) > .000001 || Math.Abs(dy) > .000001)
                result.Add(new LayoutMove(item.AtomIds.ToArray(), item.DiagramId, new(dx, dy)));
        }
        return result;
    }
}
