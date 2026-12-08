using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Rendering.Bonds;

public sealed class BondRenderer
{
    private readonly IBrush paper;
    private readonly DrawingStyle style;
    private readonly Pen bondPen;
    private readonly Pen selectedBondPen;
    public BondRenderer(IBrush? paper = null, DrawingStyle? style = null)
    {
        this.paper = paper ?? Brushes.White;
        this.style = style ?? DrawingStyle.Default;
        bondPen = new(this.style.Ink, this.style.BondThickness);
        selectedBondPen = new(new SolidColorBrush(Color.Parse("#4C9AFF")), this.style.BondThickness);
    }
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
            var kindPen = kind == BondKind.Coordinate ? pen : new Pen(pen.Brush, this.style.ArrowThickness) { DashStyle = kind == BondKind.Hydrogen ? DashStyle.Dot : DashStyle.Dash };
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
            var ox = -deltaY / length * this.style.BondSpacing * sign;
            var oy = deltaX / length * this.style.BondSpacing * sign;
            context.DrawLine(pen, new Point(start.X + deltaX / length * 7 + ox, start.Y + deltaY / length * 7 + oy),
                new Point(end.X - deltaX / length * 7 + ox, end.Y - deltaY / length * 7 + oy));
            return;
        }
        if (order == BondOrder.Aromatic && !aromaticCircle)
        {
            context.DrawLine(new Pen(pen.Brush, this.style.ArrowThickness) { DashStyle = DashStyle.Dash },
                new Point(start.X - deltaY / length * this.style.BondSpacing, start.Y + deltaX / length * this.style.BondSpacing),
                new Point(end.X - deltaY / length * this.style.BondSpacing, end.Y + deltaX / length * this.style.BondSpacing));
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
            var distance = (lineIndex - centerLine) * this.style.BondSpacing;
            var offsetX = -deltaY / length * distance;
            var offsetY = deltaX / length * distance;
            context.DrawLine(
                selected ? selectedBondPen : bondPen,
                new Point(start.X + offsetX, start.Y + offsetY),
                new Point(end.X + offsetX, end.Y + offsetY));
        }
    }

    private void DrawStereo(DrawingContext context, Point2D start, Point2D end, BondStyle style, Pen pen)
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
                context.DrawLine(new Pen(paper, this.style.BondThickness * 2 + 4), new Point(start.X, start.Y), new Point(end.X, end.Y));
            var styledPen = new Pen(pen.Brush, style == BondStyle.Bold ? this.style.BondThickness * 2 : this.style.ArrowThickness);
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
                var width = this.style.WedgeHalfWidth * t;
                context.DrawLine(new Pen(pen.Brush, this.style.ArrowThickness), new Point(start.X + dx * t - nx * width, start.Y + dy * t - ny * width),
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
                path.LineTo(new Point(end.X + nx * this.style.WedgeHalfWidth, end.Y + ny * this.style.WedgeHalfWidth));
                path.LineTo(new Point(end.X - nx * this.style.WedgeHalfWidth, end.Y - ny * this.style.WedgeHalfWidth));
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
            style == BondStyle.SolidWedge ? null : new Pen(pen.Brush, this.style.ArrowThickness), shape);
    }


    private void DrawLabel(DrawingContext context, Point2D start, Point2D end, string label, IBrush brush)
    {
        if (label.Length == 0)
            return;
        var text = new TextLayout("(" + label + ")", style.AtomTypeface, style.SmallFontSize, brush);
        var position = new Point((start.X + end.X) / 2 - text.Width / 2, (start.Y + end.Y) / 2 - text.Height - 8);
        context.FillRectangle(paper, new Rect(position, new Size(text.Width, text.Height)));
        text.Draw(context, position);
    }
}
