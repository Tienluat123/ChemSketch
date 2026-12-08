using System;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Rendering.Atoms;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Rendering.Mechanisms;

/// <summary>Draws electron flow without changing chemical bonds or assigning chemistry.</summary>
public static class MechanismArrowRenderer
{
    public static void Render(DrawingContext context, DiagramItem item, ChemicalDocument? document, Func<Atom, Point2D>? position, Pen pen, IBrush paper, bool selected, DrawingStyle? style = null)
    {
        var resolved = MechanismGeometry.Resolve(document, item, position);
        var curve = VisibleCurve(resolved, document, position, style);
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(Point(curve.Start), false);
            path.QuadraticBezierTo(Point(curve.Control), Point(curve.End));
            path.EndFigure(false);
        }

        context.DrawGeometry(null, pen, geometry);
        var tangent = curve.Tangent(1);
        var length = Math.Sqrt(tangent.X * tangent.X + tangent.Y * tangent.Y);
        if (length > .001)
        {
            var unit = new Vector(tangent.X / length, tangent.Y / length);
            var normal = new Vector(-unit.Y, unit.X);
            var end = Point(curve.End);
            var side = item.Bend < 0 ? -1 : 1;
            context.DrawLine(pen, end, end - unit * 11 + normal * (5 * side));
            if (item.Kind == DiagramItemKind.ElectronPairArrow)
                context.DrawLine(pen, end, end - unit * 11 - normal * (5 * side));
        }

        if (selected)
        {
            context.DrawEllipse(paper, pen, Point(resolved.Start), 5, 5);
            context.DrawEllipse(paper, pen, Point(resolved.End), 5, 5);
            var middle = Point(MechanismGeometry.Curve(resolved).At(.5));
            var handle = new StreamGeometry();
            using (var path = handle.Open())
            {
                path.BeginFigure(middle + new Vector(0, -6), true);
                path.LineTo(middle + new Vector(6, 0));
                path.LineTo(middle + new Vector(0, 6));
                path.LineTo(middle + new Vector(-6, 0));
                path.EndFigure(true);
            }

            context.DrawGeometry(paper, pen, handle);
        }
    }

    public static Rect Bounds(DiagramItem resolved)
    {
        var bounds = MechanismGeometry.Curve(resolved).Bounds();
        return new Rect(bounds.X - 14, bounds.Y - 14, bounds.Width + 28, bounds.Height + 28);
    }

    public static QuadraticCurve VisibleCurve(DiagramItem resolved, ChemicalDocument? document, Func<Atom, Point2D>? position = null, DrawingStyle? style = null)
    {
        var raw = MechanismGeometry.Curve(resolved);
        if (document is null)
            return raw;
        Rect? Label(DiagramAnchor? anchor)
        {
            if (anchor is not { Kind: DiagramAnchorKind.Atom, Offset: { X: 0, Y: 0 } })
                return null;
            foreach (var molecule in document.Molecules)
            {
                var atom = molecule.Atoms.FirstOrDefault(atom => atom.Id == anchor.TargetId);
                if (atom is null || AtomLabelRenderer.IsImplicitCarbon(atom))
                    continue;
                return new AtomLabelRenderer(style: style).Bounds(atom, molecule, position?.Invoke(atom) ?? atom.Position, molecule.CollapsedGroup(atom.Id)?.Alias).Inflate(4);
            }

            return null;
        }

        var start = 0d;
        var end = 1d;
        if (Label(resolved.StartAnchor)is { } startBounds)
            while (start < .4 && startBounds.Contains(Point(raw.At(start))))
                start += .005;
        if (Label(resolved.EndAnchor)is { } endBounds)
            while (end > .6 && endBounds.Contains(Point(raw.At(end))))
                end -= .005;
        var first = raw.At(start);
        var tangent = raw.Tangent(start);
        return new(first, new(first.X + tangent.X * (end - start) / 2, first.Y + tangent.Y * (end - start) / 2), raw.At(end));
    }

    private static Point Point(Point2D point) => new(point.X, point.Y);
}
