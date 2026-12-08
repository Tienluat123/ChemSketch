using System;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Rendering.Atoms;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Rendering.Groups;

public sealed class BracketRenderer
{
    private readonly IBrush paper;
    private readonly DrawingStyle style;
    private readonly AtomLabelRenderer labels;
    private readonly Pen pen;
    public BracketRenderer(IBrush? paper = null, DrawingStyle? style = null)
    {
        this.paper = paper ?? Brushes.White;
        this.style = style ?? DrawingStyle.Default;
        labels = new(paper, this.style);
        pen = new(this.style.Ink, this.style.ArrowThickness);
    }
    public void Render(DrawingContext context, Molecule molecule, ChemicalBracket bracket, Func<Atom, Point2D> getPosition)
    {
        Rect? bounds = null;
        foreach (var atom in molecule.Atoms.Where(atom => bracket.AtomIds.Contains(atom.Id) && molecule.IsAtomVisible(atom.Id)))
        {
            var position = getPosition(atom);
            var atomBounds = AtomLabelRenderer.IsImplicitCarbon(atom) ? new Rect(position.X - 4, position.Y - 4, 8, 8) : labels.Bounds(atom, molecule, position, molecule.CollapsedGroup(atom.Id)?.Alias);
            bounds = bounds?.Union(atomBounds) ?? atomBounds;
        }
        if (bounds is not Rect area)
            return;
        area = area.Inflate(18);
        foreach (var left in new[] { true, false })
        {
            var x = left ? area.Left : area.Right;
            var sign = left ? 1 : -1;
            var geometry = new StreamGeometry();
            using (var path = geometry.Open())
            {
                path.BeginFigure(new Point(x + sign * 8, area.Top), false);
                if (bracket.Kind == BracketKind.Square)
                {
                    path.LineTo(new Point(x, area.Top));
                    path.LineTo(new Point(x, area.Bottom));
                    path.LineTo(new Point(x + sign * 8, area.Bottom));
                }
                else if (bracket.Kind == BracketKind.Round)
                    path.CubicBezierTo(new Point(x - sign * 8, area.Top + area.Height * .2), new Point(x - sign * 8, area.Bottom - area.Height * .2), new Point(x + sign * 8, area.Bottom));
                else
                {
                    path.CubicBezierTo(new Point(x - sign * 3, area.Top), new Point(x + sign * 3, area.Center.Y - 8), new Point(x - sign * 6, area.Center.Y));
                    path.CubicBezierTo(new Point(x + sign * 3, area.Center.Y + 8), new Point(x - sign * 3, area.Bottom), new Point(x + sign * 8, area.Bottom));
                }
                path.EndFigure(false);
            }
            context.DrawGeometry(null, pen, geometry);
        }
        if (bracket.RepeatLabel.Length > 0)
            DrawText(context, bracket.RepeatLabel, new Point(area.Right + 5, area.Bottom - 5));
        if (bracket.Charge != 0)
        {
            var magnitude = Math.Abs((long)bracket.Charge);
            DrawText(context, (magnitude == 1 ? "" : magnitude.ToString()) + (bracket.Charge > 0 ? "+" : "−"), new Point(area.Right + 5, area.Top - 12));
        }
    }
    private void DrawText(DrawingContext context, string value, Point position)
    {
        var text = new TextLayout(value, style.AtomTypeface, style.ConditionFontSize, style.Ink);
        context.FillRectangle(paper, new Rect(position, new Size(text.Width, text.Height)));
        text.Draw(context, position);
    }
}
