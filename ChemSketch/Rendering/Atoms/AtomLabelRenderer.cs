using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Rendering.Atoms;

/// <summary>Builds the anchored label once conceptually: element, H, isotope, charge and electrons.</summary>
public sealed class AtomLabelRenderer
{
    private readonly IBrush paper;
    public AtomLabelRenderer(IBrush? paper = null) => this.paper = paper ?? Brushes.White;
    private sealed record LabelPart(TextLayout Text, Point Position);
    private sealed record Label(IReadOnlyList<LabelPart> Parts, Rect Bounds, IReadOnlyList<Point> Dots);

    public static bool IsImplicitCarbon(Atom atom) => atom.Element.Symbol == "C" && atom.Charge == 0
        && !atom.ShowCarbonLabel && atom.Notation.LabelKind == AtomLabelKind.Element
        && atom.Notation.IsotopeMass is null && atom.Notation.HydrogenCount is null
        && atom.Notation.LonePairCount == 0 && atom.Notation.RadicalElectrons == 0
        && atom.Notation.PartialCharge == PartialCharge.None && atom.Notation.StereoLabel.Length == 0;

    public Rect Bounds(Atom atom, Molecule molecule, Point2D position, string? alias = null) => Build(atom, molecule, position, alias).Bounds;

    public void Draw(DrawingContext context, Atom atom, Molecule molecule, Point2D position, string? alias = null)
    {
        var label = Build(atom, molecule, position, alias);
        context.FillRectangle(paper, label.Bounds.Inflate(2));
        foreach (var part in label.Parts)
            part.Text.Draw(context, part.Position);
        foreach (var point in label.Dots)
            context.DrawEllipse(Brushes.Black, null, point, 1.7, 1.7);
    }

    public double Inset(Atom atom, Molecule molecule, Point2D start, Point2D end, string? alias = null)
    {
        if (alias is null && IsImplicitCarbon(atom))
            return 0;
        var bounds = Build(atom, molecule, start, alias).Bounds.Inflate(4);
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < .001)
            return 0;
        var horizontal = Math.Abs(dx) < .001 ? double.PositiveInfinity
            : ((dx > 0 ? bounds.Right : bounds.Left) - start.X) / (dx / length);
        var vertical = Math.Abs(dy) < .001 ? double.PositiveInfinity
            : ((dy > 0 ? bounds.Bottom : bounds.Top) - start.Y) / (dy / length);
        return Math.Max(0, Math.Min(horizontal, vertical));
    }

    private static Label Build(Atom atom, Molecule molecule, Point2D center, string? alias)
    {
        var notation = atom.Notation;
        var brush = new SolidColorBrush(Color.Parse(atom.Element.Symbol switch
        {
            "O" => "#C95F57",
            "N" => "#4676AA",
            "S" => "#AB7B22",
            "F" or "Cl" => "#398267",
            _ => "#344653"
        }));
        var symbol = alias is not null ? SubscriptDigits(alias) : (notation.LabelKind == AtomLabelKind.Element ? atom.Element.Symbol
            : notation.LabelKind == AtomLabelKind.AttachmentPoint ? "*" : SubscriptDigits(notation.QueryLabel));
        var isotopeSymbol = alias is null && atom.Element.Symbol == "H" && notation.UseIsotopeSymbol && notation.IsotopeMass is 2 or 3;
        if (isotopeSymbol)
            symbol = notation.IsotopeMass == 2 ? "D" : "T";
        var parts = new List<LabelPart>();
        var main = new TextLayout(symbol, Typeface.Default, 18, brush);
        var mainPosition = new Point(center.X - main.Width / 2, center.Y - main.Height / 2);
        parts.Add(new(main, mainPosition));
        var bounds = new Rect(mainPosition, new Size(main.Width, main.Height));
        void Add(string text, double size, Point position)
        {
            var layout = new TextLayout(text, Typeface.Default, size, brush);
            parts.Add(new(layout, position));
            bounds = bounds.Union(new Rect(position, new Size(layout.Width, layout.Height)));
        }
        if (notation.IsotopeMass is int mass && !isotopeSymbol && alias is null)
        {
            var isotope = new TextLayout(mass.ToString(), Typeface.Default, 11, brush);
            Add(mass.ToString(), 11, new(mainPosition.X - isotope.Width - 1, mainPosition.Y - 4));
        }
        if (alias is null && notation.ShowHydrogens && notation.LabelKind == AtomLabelKind.Element && atom.Element.Symbol != "H")
        {
            var count = HydrogenCalculator.Count(molecule, atom);
            if (count > 0)
            {
                var hydrogens = "H" + (count == 1 ? "" : SubscriptDigits(count.ToString()));
                var layout = new TextLayout(hydrogens, Typeface.Default, 18, brush);
                var neighbors = molecule.Bonds.Where(bond => bond.IsStructural && (bond.StartAtomId == atom.Id || bond.EndAtomId == atom.Id))
                    .Select(bond => molecule.Atoms.First(candidate => candidate.Id == (bond.StartAtomId == atom.Id ? bond.EndAtomId : bond.StartAtomId))).ToArray();
                var prefix = neighbors.Length == 1 && neighbors[0].Position.X > atom.Position.X + 5;
                Add(hydrogens, 18, new(prefix ? bounds.Left - layout.Width : mainPosition.X + main.Width, mainPosition.Y));
            }
        }
        // A condensed group shows its net charge, not the charge of its attachment atom.
        var charge = alias is not null && molecule.CollapsedGroup(atom.Id) is { } group
            ? molecule.Atoms.Where(member => group.AtomIds.Contains(member.Id)).Sum(member => member.Charge)
            : atom.Charge;
        if (charge != 0)
        {
            var magnitude = Math.Abs((long)charge);
            Add((magnitude == 1 ? "" : magnitude.ToString()) + (charge > 0 ? "+" : "−"), 12, new(bounds.Right + 1, mainPosition.Y - 4));
        }
        if (notation.PartialCharge != PartialCharge.None)
            Add(notation.PartialCharge == PartialCharge.Positive ? "δ+" : "δ−", 11, new(bounds.Right + 2, mainPosition.Y - 4));
        if (notation.StereoLabel.Length > 0)
            Add("(" + notation.StereoLabel + ")", 11, new(bounds.Right + 3, center.Y + 8));
        var dots = new List<Point>();
        double[] angles = [-Math.PI / 2, Math.PI / 2, 0, Math.PI, -Math.PI / 4, 3 * Math.PI / 4, -3 * Math.PI / 4, Math.PI / 4];
        for (var index = 0; index < notation.LonePairCount + notation.RadicalElectrons; index++)
        {
            var total = notation.LonePairCount + notation.RadicalElectrons;
            var angle = total > angles.Length ? -Math.PI / 2 + index * Math.Tau / total : angles[index];
            var radiusX = main.Width / 2 + 8;
            var radiusY = main.Height / 2 + 7;
            var dotCenter = new Point(center.X + Math.Cos(angle) * radiusX, center.Y + Math.Sin(angle) * radiusY);
            // Electron marks belong to the element symbol, not to the combined H label.
            for (var clearance = 0; clearance < 8 && parts.Any(part => new Rect(part.Position, new Size(part.Text.Width, part.Text.Height)).Inflate(4).Contains(dotCenter)); clearance++)
            {
                radiusX += 6;
                radiusY += 6;
                dotCenter = new Point(center.X + Math.Cos(angle) * radiusX, center.Y + Math.Sin(angle) * radiusY);
            }
            if (index < notation.LonePairCount)
            {
                dots.Add(new(dotCenter.X - Math.Sin(angle) * 2.5, dotCenter.Y + Math.Cos(angle) * 2.5));
                dots.Add(new(dotCenter.X + Math.Sin(angle) * 2.5, dotCenter.Y - Math.Cos(angle) * 2.5));
            }
            else
                dots.Add(dotCenter);
        }
        foreach (var dot in dots)
            bounds = bounds.Union(new Rect(dot.X - 2, dot.Y - 2, 4, 4));
        return new(parts, bounds, dots);
    }

    private static string SubscriptDigits(string text) => string.Concat(text.Select(character => char.IsAsciiDigit(character) ? "₀₁₂₃₄₅₆₇₈₉"[character - '0'] : character));
}
