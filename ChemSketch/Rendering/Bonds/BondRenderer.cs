using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Rendering.Bonds;

public sealed class BondRenderer
{
    private readonly IBrush paper;
    public BondRenderer(IBrush? paper = null) => this.paper = paper ?? Brushes.White;
    private const double BondLineSpacing = 6;
    private readonly Pen bondPen = new(new SolidColorBrush(Color.Parse("#27343E")), 3);
    private readonly Pen selectedBondPen = new(new SolidColorBrush(Color.Parse("#4C9AFF")), 3);
    public void Draw(
        DrawingContext context,
        Point2D start,
        Point2D end,
        BondOrder order,
        bool selected,
        double startInset = 0,
        double endInset = 0, BondStyle style = BondStyle.Plain, bool reversed = false,
        Point2D? ringCenter = null, bool aromaticCircle = false, BondKind kind = BondKind.Covalent, bool directionReversed = false, string label = "")
    {
        var deltaX = end.X - start.X;
        var deltaY = end.Y - start.Y;
        var length = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
        if (!double.IsFinite(length) || length < 0.001 || length <= startInset + endInset)
        {
            return;
        }

        start = new Point2D(start.X + deltaX / length * startInset, start.Y + deltaY / length * startInset);
        end = new Point2D(end.X - deltaX / length * endInset, end.Y - deltaY / length * endInset);

        var pen = selected ? selectedBondPen : bondPen;
        DrawLabel(context, start, end, label, pen.Brush!);
        if (kind != BondKind.Covalent)
        {
            if (directionReversed)
                (start, end) = (end, start);
            var kindPen = kind == BondKind.Coordinate ? pen : new Pen(pen.Brush, 2) { DashStyle = kind == BondKind.Hydrogen ? DashStyle.Dot : DashStyle.Dash };
            context.DrawLine(kindPen, new Point(start.X, start.Y), new Point(end.X, end.Y));
            if (kind == BondKind.Coordinate)
            {
                var direction = new Vector(end.X - start.X, end.Y - start.Y);
                direction /= direction.Length;
                var normal = new Vector(-direction.Y, direction.X);
                var tip = new Point(end.X, end.Y);
                context.DrawLine(pen, tip, tip - direction * 10 + normal * 4);
                context.DrawLine(pen, tip, tip - direction * 10 - normal * 4);
            }
            return;
        }
        if (style != BondStyle.Plain)
        {
            DrawStereo(context, reversed ? end : start, reversed ? start : end, style, pen);
            return;
        }
        if (order == BondOrder.Double && ringCenter is Point2D center)
        {
            context.DrawLine(pen, new Point(start.X, start.Y), new Point(end.X, end.Y));
            var sign = deltaX * (center.Y - start.Y) - deltaY * (center.X - start.X) >= 0 ? 1 : -1;
            var ox = -deltaY / length * BondLineSpacing * sign;
            var oy = deltaX / length * BondLineSpacing * sign;
            context.DrawLine(pen, new Point(start.X + deltaX / length * 7 + ox, start.Y + deltaY / length * 7 + oy),
                new Point(end.X - deltaX / length * 7 + ox, end.Y - deltaY / length * 7 + oy));
            return;
        }
        if (order == BondOrder.Aromatic && !aromaticCircle)
        {
            context.DrawLine(new Pen(pen.Brush, 2) { DashStyle = DashStyle.Dash },
                new Point(start.X - deltaY / length * 5, start.Y + deltaX / length * 5),
                new Point(end.X - deltaY / length * 5, end.Y + deltaX / length * 5));
        }

        var lineCount = order switch
        {
            BondOrder.Double => 2,
            BondOrder.Triple => 3,
            _ => 1
        };

        // Offset strokes perpendicular to the bond, centered around its original line.
        var centerLine = (lineCount - 1) / 2d;
        for (var lineIndex = 0; lineIndex < lineCount; lineIndex++)
        {
            var distance = (lineIndex - centerLine) * BondLineSpacing;
            var offsetX = -deltaY / length * distance;
            var offsetY = deltaX / length * distance;
            context.DrawLine(
                selected ? selectedBondPen : bondPen,
                new Point(start.X + offsetX, start.Y + offsetY),
                new Point(end.X + offsetX, end.Y + offsetY));
        }
    }

    private static void DrawStereo(DrawingContext context, Point2D start, Point2D end, BondStyle style, Pen pen)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < .001)
            return;
        var nx = -dy / length;
        var ny = dx / length;
        if (style is BondStyle.Dashed or BondStyle.Dotted or BondStyle.Bold)
        {
            if (style == BondStyle.Bold)
                context.DrawLine(new Pen(Brushes.White, 10), new Point(start.X, start.Y), new Point(end.X, end.Y));
            var styledPen = new Pen(pen.Brush, style == BondStyle.Bold ? 6 : 2);
            if (style != BondStyle.Bold)
                styledPen.DashStyle = style == BondStyle.Dotted ? DashStyle.Dot : DashStyle.Dash;
            context.DrawLine(styledPen, new Point(start.X, start.Y), new Point(end.X, end.Y));
            return;
        }
        if (style == BondStyle.HashedWedge)
        {
            for (var index = 1; index <= 7; index++)
            {
                var t = index / 8d;
                var width = 7 * t;
                context.DrawLine(new Pen(pen.Brush, 2), new Point(start.X + dx * t - nx * width, start.Y + dy * t - ny * width),
                    new Point(start.X + dx * t + nx * width, start.Y + dy * t + ny * width));
            }
            return;
        }
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(new Point(start.X, start.Y), style == BondStyle.SolidWedge);
            if (style == BondStyle.SolidWedge)
            {
                path.LineTo(new Point(end.X + nx * 7, end.Y + ny * 7));
                path.LineTo(new Point(end.X - nx * 7, end.Y - ny * 7));
            }
            else
            for (var index = 1; index <= 48; index++)
            {
                var t = index / 48d;
                var offset = 3 * Math.Sin(t * Math.PI * 8);
                path.LineTo(new Point(start.X + dx * t + nx * offset, start.Y + dy * t + ny * offset));
            }
            path.EndFigure(style == BondStyle.SolidWedge);
        }
        context.DrawGeometry(style == BondStyle.SolidWedge ? pen.Brush : null,
            style == BondStyle.SolidWedge ? null : new Pen(pen.Brush, 2), shape);
    }


    private void DrawLabel(DrawingContext context, Point2D start, Point2D end, string label, IBrush brush)
    {
        if (label.Length == 0)
            return;
        var text = new TextLayout("(" + label + ")", Typeface.Default, 12, brush);
        var position = new Point((start.X + end.X) / 2 - text.Width / 2, (start.Y + end.Y) / 2 - text.Height - 8);
        context.FillRectangle(paper, new Rect(position, new Size(text.Width, text.Height)));
        text.Draw(context, position);
    }
}
