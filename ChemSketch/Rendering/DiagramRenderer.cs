using System;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Rendering.Mechanisms;

namespace ChemSketch.Rendering;

public sealed class DiagramRenderer
{
    private readonly IBrush paper;
    public DiagramRenderer(IBrush? paper = null) => this.paper = paper ?? Brushes.White;
    private readonly IBrush ink = new SolidColorBrush(Color.Parse("#27343E"));
    private readonly IBrush blue = new SolidColorBrush(Color.Parse("#4C9AFF"));

    public void Render(DrawingContext context, DiagramItem item, bool selected = false, ChemicalDocument? document = null, Func<Atom, Point2D>? position = null)
    {
        if (item.IsElectronFlow)
        {
            MechanismArrowRenderer.Render(context, item, document, position, new Pen(selected ? blue : ink, 2), paper, selected);
            return;
        }
        var brush = selected ? blue : ink;
        var pen = new Pen(brush, 2);
        if (item.Kind is DiagramItemKind.Text or DiagramItemKind.Plus)
        {
            var text = Layout(item.Kind == DiagramItemKind.Plus ? "+" : item.Text, item.Kind == DiagramItemKind.Plus ? 24 : 16, brush);
            context.DrawRectangle(paper, null, new Rect(item.Start.X - 2, item.Start.Y - 1, text.Width + 4, text.Height + 2));
            text.Draw(context, new Point(item.Start.X, item.Start.Y));
            if (selected)
                context.DrawRectangle(null, new Pen(blue, 1), new Rect(item.Start.X - 4, item.Start.Y - 3, text.Width + 8, text.Height + 6));
            return;
        }
        var start = new Point(item.Start.X, item.Start.Y);
        var end = new Point(item.End.X, item.End.Y);
        var delta = new Vector(end.X - start.X, end.Y - start.Y);
        var length = delta.Length;
        if (length < .001)
            return;
        var normal = new Vector(-delta.Y / length, delta.X / length);
        if (item.Kind == DiagramItemKind.EquilibriumArrow)
        {
            Arrow(context, start - normal * 4, end - normal * 4, pen, true);
            Arrow(context, end + normal * 4, start + normal * 4, pen, true);
        }
        else
            Arrow(context, start, end, pen, false);
        var middle = new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
        Label(context, item.AboveText, middle, true, brush);
        Label(context, item.BelowText, middle, false, brush);
        if (selected)
        {
            context.DrawEllipse(Brushes.White, pen, start, 5, 5);
            context.DrawEllipse(Brushes.White, pen, end, 5, 5);
        }
    }

    public static Rect Bounds(DiagramItem item, ChemicalDocument? document = null)
    {
        if (item.IsElectronFlow)
            return MechanismArrowRenderer.Bounds(MechanismGeometry.Resolve(document, item));
        if (item.Kind is DiagramItemKind.Text or DiagramItemKind.Plus)
        {
            var text = Layout(item.Kind == DiagramItemKind.Plus ? "+" : item.Text, item.Kind == DiagramItemKind.Plus ? 24 : 16, Brushes.Black);
            return new Rect(item.Start.X - 5, item.Start.Y - 5, text.Width + 10, text.Height + 10);
        }
        var result = new Rect(new Point(Math.Min(item.Start.X, item.End.X) - 10, Math.Min(item.Start.Y, item.End.Y) - 10),
            new Point(Math.Max(item.Start.X, item.End.X) + 10, Math.Max(item.Start.Y, item.End.Y) + 10));
        var middle = new Point((item.Start.X + item.End.X) / 2, (item.Start.Y + item.End.Y) / 2);
        foreach (var above in new[] { true, false })
        {
            var text = Layout(above ? item.AboveText : item.BelowText, 13, Brushes.Black);
            var position = new Point(middle.X - text.Width / 2, above ? middle.Y - 12 - text.Height : middle.Y + 12);
            result = result.Union(new Rect(position, new Size(text.Width, text.Height)));
        }
        return result;
    }

    public static bool Hit(DiagramItem item, Point point, ChemicalDocument? document = null)
    {
        if (item.IsElectronFlow)
        {
            var resolved = MechanismGeometry.Resolve(document, item);
            return MechanismArrowRenderer.VisibleCurve(resolved, document).Hit(new(point.X, point.Y), 10);
        }
        if (!Bounds(item, document).Contains(point))
            return false;
        if (item.Kind is DiagramItemKind.Text or DiagramItemKind.Plus)
            return true;
        var middle = new Point((item.Start.X + item.End.X) / 2, (item.Start.Y + item.End.Y) / 2);
        foreach (var above in new[] { true, false })
        {
            var text = Layout(above ? item.AboveText : item.BelowText, 13, Brushes.Black);
            if (text.Width > 0 && new Rect(new Point(middle.X - text.Width / 2, above ? middle.Y - 12 - text.Height : middle.Y + 12), new Size(text.Width, text.Height)).Contains(point))
                return true;
        }
        var dx = item.End.X - item.Start.X;
        var dy = item.End.Y - item.Start.Y;
        var squared = dx * dx + dy * dy;
        if (squared < .001)
            return false;
        var t = Math.Clamp(((point.X - item.Start.X) * dx + (point.Y - item.Start.Y) * dy) / squared, 0, 1);
        return Math.Pow(point.X - item.Start.X - t * dx, 2) + Math.Pow(point.Y - item.Start.Y - t * dy, 2) <= 100;
    }

    private static TextLayout Layout(string text, double size, IBrush brush) => new(text, Typeface.Default, size, brush);
    private void Label(DrawingContext context, string value, Point middle, bool above, IBrush brush)
    {
        if (string.IsNullOrEmpty(value))
            return;
        var text = Layout(value, 13, brush);
        var position = new Point(middle.X - text.Width / 2, above ? middle.Y - 12 - text.Height : middle.Y + 12);
        context.DrawRectangle(paper, null, new Rect(position, new Size(text.Width, text.Height)));
        text.Draw(context, position);
    }
    private static void Arrow(DrawingContext context, Point start, Point end, Pen pen, bool half)
    {
        var delta = new Vector(end.X - start.X, end.Y - start.Y);
        var unit = delta / delta.Length;
        var normal = new Vector(-unit.Y, unit.X);
        context.DrawLine(pen, start, end);
        context.DrawLine(pen, end, end - unit * 11 - normal * 5);
        if (!half)
            context.DrawLine(pen, end, end - unit * 11 + normal * 5);
    }
}
