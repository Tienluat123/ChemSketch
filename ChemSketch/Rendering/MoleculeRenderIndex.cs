using System;
using System.Collections.Generic;
using System.Linq;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Rendering;

/// <summary>Geometry lookups for one frame. Rebuilt for drag previews, so positions never become stale.</summary>
internal sealed class MoleculeRenderIndex
{
    internal sealed record RingEdge(Point2D Center, bool HasAromaticCircle);
    public Dictionary<Guid, Atom> Atoms { get; }
    public Dictionary<Guid, Point2D> Positions { get; }
    public HashSet<Guid> Hidden { get; }
    public HashSet<Guid> NewmanBackAtoms { get; }
    public List<Ring> CircleRings { get; } = new();
    private readonly Dictionary<(Guid, Guid), RingEdge> ringEdges = new();

    public MoleculeRenderIndex(Molecule molecule, Func<Atom, Point2D> position)
    {
        Atoms = molecule.Atoms.ToDictionary(atom => atom.Id);
        Positions = molecule.Atoms.ToDictionary(atom => atom.Id, position);
        Hidden = molecule.Atoms.Where(atom => !molecule.IsAtomVisible(atom.Id)).Select(atom => atom.Id).ToHashSet();
        NewmanBackAtoms = molecule.Projections.Where(item => item.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered)
            .Select(item => item.AtomIds[1]).ToHashSet();
        var bonds = molecule.Bonds.ToDictionary(bond => Key(bond.StartAtomId, bond.EndAtomId));
        foreach (var ring in molecule.Rings)
        {
            var edges = Enumerable.Range(0, ring.AtomIds.Count).Select(i => Key(ring.AtomIds[i], ring.AtomIds[(i + 1) % ring.AtomIds.Count])).ToArray();
            var circle = ring.Template == RingTemplate.Aromatic && edges.All(edge =>
                bonds.TryGetValue(edge, out var bond) && bond.Order == BondOrder.Aromatic && bond.Style == BondStyle.Plain);
            if (circle) CircleRings.Add(ring);
            var center = new Point2D(ring.AtomIds.Average(id => Positions[id].X), ring.AtomIds.Average(id => Positions[id].Y));
            foreach (var edge in edges)
                ringEdges[edge] = ringEdges.TryGetValue(edge, out var first)
                    ? first with { HasAromaticCircle = first.HasAromaticCircle || circle } : new(center, circle);
        }
    }

    public RingEdge? RingFor(Bond bond) => ringEdges.GetValueOrDefault(Key(bond.StartAtomId, bond.EndAtomId));
    private static (Guid, Guid) Key(Guid first, Guid second) => first.CompareTo(second) < 0 ? (first, second) : (second, first);
}
