using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Rendering.Atoms;

/// <summary>Builds the anchored label once conceptually: element, H, isotope, charge and electrons.</summary>
public sealed class AtomLabelRenderer
{
    private readonly IBrush paper;
    private readonly DrawingStyle style;
    private const int MaximumCachedLabels = 512;
    private readonly Dictionary<LabelKey, Label> cache = new();
    private readonly Dictionary<Guid, LabelKey> frameKeys = new();
    private Molecule? frameMolecule;
    private readonly record struct LabelKey(string Element, AtomNotation Notation, string? Alias, int Charge, int Hydrogens, bool Prefix);

    internal void BeginMolecule(Molecule molecule)
    {
        frameMolecule = molecule;
        frameKeys.Clear();
    }
    public AtomLabelRenderer(IBrush? paper = null, DrawingStyle? style = null)
    {
        this.paper = paper ?? Brushes.White;
        this.style = style ?? DrawingStyle.Default;
    }
    private sealed record LabelPart(TextLayout Text, Point Position);
    private sealed record Label(IReadOnlyList<LabelPart> Parts, Rect Bounds, IReadOnlyList<Point> Dots);

    public static bool IsImplicitCarbon(Atom atom) => atom.Element.Symbol == "C" && atom.Charge == 0
        && !atom.ShowCarbonLabel && atom.Notation.LabelKind == AtomLabelKind.Element
        && atom.Notation.IsotopeMass is null && atom.Notation.HydrogenCount is null
        && atom.Notation.LonePairCount == 0 && atom.Notation.RadicalElectrons == 0
        && atom.Notation.PartialCharge == PartialCharge.None && atom.Notation.StereoLabel.Length == 0;

    public Rect Bounds(Atom atom, Molecule molecule, Point2D position, string? alias = null)
        => GetLabel(atom, molecule, alias).Bounds.Translate(new Vector(position.X, position.Y));

    public void Draw(DrawingContext context, Atom atom, Molecule molecule, Point2D position, string? alias = null)
    {
        var label = GetLabel(atom, molecule, alias);
        using var translation = context.PushTransform(Matrix.CreateTranslation(position.X, position.Y));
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
        var bounds = Bounds(atom, molecule, start, alias).Inflate(4);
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

    private Label GetLabel(Atom atom, Molecule molecule, string? alias)
    {
        var inFrame = ReferenceEquals(frameMolecule, molecule);
        if (!inFrame || !frameKeys.TryGetValue(atom.Id, out var key))
        {
            var hydrogens = alias is null && atom.Notation.ShowHydrogens && atom.Notation.LabelKind == AtomLabelKind.Element
                && atom.Element.Symbol != "H" ? HydrogenCalculator.Count(molecule, atom) : 0;
            var neighbors = hydrogens > 0 ? molecule.Bonds.Where(bond => bond.IsStructural
                && (bond.StartAtomId == atom.Id || bond.EndAtomId == atom.Id)).ToArray() : [];
            var prefix = neighbors.Length == 1 && molecule.Atoms.First(candidate => candidate.Id ==
                (neighbors[0].StartAtomId == atom.Id ? neighbors[0].EndAtomId : neighbors[0].StartAtomId)).Position.X > atom.Position.X + 5;
            var charge = alias is not null && molecule.CollapsedGroup(atom.Id) is { } group
                ? molecule.Atoms.Where(member => group.AtomIds.Contains(member.Id)).Sum(member => member.Charge) : atom.Charge;
            key = new(atom.Element.Symbol, atom.Notation, alias, charge, hydrogens, prefix);
            if (inFrame) frameKeys[atom.Id] = key;
        }
        if (cache.TryGetValue(key, out var label)) return label;
        // Layout is relative to (0,0), so moving/panning reuses glyphs without caching stale coordinates.
        if (cache.Count >= MaximumCachedLabels) cache.Clear();
        label = Build(key);
        cache[key] = label;
        return label;
    }

    private Label Build(LabelKey key)
    {
        var center = new Point2D(0, 0);
        var notation = key.Notation;
        var alias = key.Alias;
        var brush = style.ElementBrush(key.Element);
        var symbol = alias is not null ? SubscriptDigits(alias) : (notation.LabelKind == AtomLabelKind.Element ? key.Element
            : notation.LabelKind == AtomLabelKind.AttachmentPoint ? "*" : SubscriptDigits(notation.QueryLabel));
        var isotopeSymbol = alias is null && key.Element == "H" && notation.UseIsotopeSymbol && notation.IsotopeMass is 2 or 3;
        if (isotopeSymbol)
            symbol = notation.IsotopeMass == 2 ? "D" : "T";
        var parts = new List<LabelPart>();
        var main = new TextLayout(symbol, style.AtomTypeface, style.AtomFontSize, brush);
        var mainPosition = new Point(center.X - main.Width / 2, center.Y - main.Height / 2);
        parts.Add(new(main, mainPosition));
        var bounds = new Rect(mainPosition, new Size(main.Width, main.Height));
        void Add(string text, double size, Point position)
        {
            var layout = new TextLayout(text, style.AtomTypeface, size * style.FontScale, brush);
            parts.Add(new(layout, position));
            bounds = bounds.Union(new Rect(position, new Size(layout.Width, layout.Height)));
        }
        if (notation.IsotopeMass is int mass && !isotopeSymbol && alias is null)
        {
            var isotope = new TextLayout(mass.ToString(), style.AtomTypeface, 11 * style.FontScale, brush);
            Add(mass.ToString(), 11, new(mainPosition.X - isotope.Width - 1, mainPosition.Y - 4));
        }
        if (key.Hydrogens > 0)
        {
            var hydrogens = "H" + (key.Hydrogens == 1 ? "" : SubscriptDigits(key.Hydrogens.ToString()));
            var layout = new TextLayout(hydrogens, style.AtomTypeface, style.AtomFontSize, brush);
            Add(hydrogens, 18, new(key.Prefix ? bounds.Left - layout.Width : mainPosition.X + main.Width, mainPosition.Y));
        }
        // A condensed group shows its net charge, not the charge of its attachment atom.
        var charge = key.Charge;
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
