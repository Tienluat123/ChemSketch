using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Rendering.Atoms;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Rendering;

// Editor adornments use screen-sized padding and strokes, independently of the chemical drawing.
public sealed class CanvasFeedbackRenderer
{
    private readonly AtomLabelRenderer labels;
    private readonly DrawingStyle style;

    public CanvasFeedbackRenderer(DrawingStyle style)
    {
        this.style = style;
        labels = new(style: style);
    }

    public IReadOnlyList<Rect> AtomFrames(ChemicalDocument document, IReadOnlySet<Guid> ids,
        Func<Atom, Point2D> position, double zoom)
    {
        if (ids.Count == 0) return [];
        var frames = new List<Rect>();
        foreach (var molecule in document.Molecules)
        {
            labels.BeginMolecule(molecule);
            foreach (var component in SelectedComponents(molecule, ids))
                if (ComponentFrame(molecule, component, position, zoom) is { } frame) frames.Add(frame);
        }
        return frames;
    }

    private static IEnumerable<IReadOnlyList<Atom>> SelectedComponents(Molecule molecule, IReadOnlySet<Guid> ids)
    {
        var atoms = molecule.Atoms.Where(atom => ids.Contains(atom.Id)).ToDictionary(atom => atom.Id);
        var remaining = atoms.Keys.ToHashSet();
        var edges = molecule.Bonds.Where(bond => bond.IsStructural)
            .SelectMany(bond => new[] { (From: bond.StartAtomId, To: bond.EndAtomId), (From: bond.EndAtomId, To: bond.StartAtomId) })
            .ToLookup(edge => edge.From, edge => edge.To);
        while (remaining.Count > 0)
        {
            var component = new List<Atom>();
            var queue = new Queue<Guid>();
            var seed = remaining.First();
            remaining.Remove(seed);
            queue.Enqueue(seed);
            while (queue.TryDequeue(out var current))
            {
                component.Add(atoms[current]);
                foreach (var neighbor in edges[current])
                    if (remaining.Remove(neighbor)) queue.Enqueue(neighbor);
            }
            yield return component;
        }
    }

    private Rect? ComponentFrame(Molecule molecule, IReadOnlyList<Atom> atoms, Func<Atom, Point2D> position, double zoom)
    {
        Rect? bounds = null;
        foreach (var atom in atoms.Where(atom => molecule.IsAtomVisible(atom.Id)))
        {
            var point = position(atom);
            var alias = molecule.CollapsedGroup(atom.Id)?.Alias;
            var area = alias is null && AtomLabelRenderer.IsImplicitCarbon(atom)
                ? new Rect(point.X, point.Y, 0, 0) : labels.Bounds(atom, molecule, point, alias);
            if (molecule.Projections.Any(projection => projection.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered
                && projection.AtomIds[1] == atom.Id))
                area = area.Union(new Rect(point.X - 22, point.Y - 22, 44, 44));
            // An implicit carbon has zero-sized label bounds; Rect.Union would discard it.
            bounds = bounds is { } previous
                ? new Rect(new Point(Math.Min(previous.Left, area.Left), Math.Min(previous.Top, area.Top)),
                    new Point(Math.Max(previous.Right, area.Right), Math.Max(previous.Bottom, area.Bottom)))
                : area;
        }
        if (bounds is not { } result) return null;
        if (atoms.Count > 1) return result.Inflate(12 / zoom);
        result = result.Inflate(4 / zoom);
        var width = Math.Max(result.Width, 18 / zoom);
        var height = Math.Max(result.Height, 18 / zoom);
        return new Rect(result.Center.X - width / 2, result.Center.Y - height / 2, width, height);
    }

    public void DrawAtoms(DrawingContext context, ChemicalDocument document, IReadOnlySet<Guid> ids,
        Func<Atom, Point2D> position, Pen pen, double zoom)
    {
        foreach (var frame in AtomFrames(document, ids, position, zoom)) DrawFrame(context, frame, pen, zoom);
    }

    public void DrawBond(DrawingContext context, ChemicalDocument document, Guid? id, Func<Atom, Point2D> position, Pen pen, double zoom)
    {
        if (id is null) return;
        var molecule = document.Molecules.FirstOrDefault(molecule => molecule.Bonds.Any(bond => bond.Id == id));
        var bond = molecule?.Bonds.FirstOrDefault(bond => bond.Id == id);
        if (molecule is null || bond is null || !molecule.IsAtomVisible(bond.StartAtomId) || !molecule.IsAtomVisible(bond.EndAtomId)) return;
        var start = position(molecule.Atoms.First(atom => atom.Id == bond.StartAtomId));
        var end = position(molecule.Atoms.First(atom => atom.Id == bond.EndAtomId));
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < .001) return;
        var halfHeight = Math.Max(style.BondSpacing, style.WedgeHalfWidth) + 3 / zoom;
        using var transform = context.PushTransform(Matrix.CreateRotation(Math.Atan2(dy, dx)) * Matrix.CreateTranslation(start.X, start.Y));
        DrawFrame(context, new Rect(0, -halfHeight, length, 2 * halfHeight), pen, zoom);
    }

    public static void DrawFrame(DrawingContext context, Rect bounds, Pen pen, double zoom)
        => context.DrawRectangle(null, pen, bounds, 4 / zoom, 4 / zoom);
}
