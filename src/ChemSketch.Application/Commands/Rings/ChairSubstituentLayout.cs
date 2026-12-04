using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Rings;

internal static class ChairSubstituentLayout
{
    public static void Place(Molecule molecule, Ring ring, RingSubstituent item, RingFrame frame)
    {
        var bond = molecule.Bonds.First(candidate => candidate.Id == item.BondId);
        var otherId = bond.StartAtomId == item.AnchorAtomId ? bond.EndAtomId : bond.StartAtomId;
        var members = ring.AtomIds.ToHashSet();
        if (members.Contains(otherId))
            throw new ArgumentException("Choose a bond outside the chair.");
        var branch = new HashSet<Guid> { otherId };
        var queue = new Queue<Guid>();
        queue.Enqueue(otherId);
        while (queue.TryDequeue(out var current))
            foreach (var edge in molecule.Bonds.Where(candidate => candidate.IsStructural && (candidate.StartAtomId == current || candidate.EndAtomId == current)))
            {
                var next = edge.StartAtomId == current ? edge.EndAtomId : edge.StartAtomId;
                if (members.Contains(next))
                {
                    if (edge.Id != bond.Id)
                        throw new ArgumentException("A branch connected to two chair atoms cannot be repositioned independently.");
                }
                else if (branch.Add(next))
                    queue.Enqueue(next);
            }
        var index = ring.AtomIds.ToList().IndexOf(item.AnchorAtomId);
        var vector = frame.Vector(ChairGeometry.SubstituentVector(ring.Template, index, item.Face));
        var anchor = molecule.Atoms.First(atom => atom.Id == item.AnchorAtomId).Position;
        var other = molecule.Atoms.First(atom => atom.Id == otherId).Position;
        var delta = new Point2D(anchor.X + vector.X - other.X, anchor.Y + vector.Y - other.Y);
        foreach (var atom in molecule.Atoms.Where(atom => branch.Contains(atom.Id)))
            atom.Position = MolecularGraph.Translate(atom.Position, delta);
    }
}
