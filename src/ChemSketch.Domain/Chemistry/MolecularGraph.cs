using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Domain.Chemistry;

public static class MolecularGraph
{
    public static HashSet<Guid> ConnectedAtoms(ChemicalDocument document, Guid seed)
    {
        var molecule = document.Molecules.FirstOrDefault(molecule => molecule.ContainsAtom(seed))
            ?? throw new InvalidOperationException("The atom does not belong to the document.");
        var found = new HashSet<Guid> { seed };
        var queue = new Queue<Guid>();
        queue.Enqueue(seed);
        while (queue.TryDequeue(out var current))
        {
            foreach (var bond in molecule.Bonds.Where(bond => bond.IsStructural && (bond.StartAtomId == current || bond.EndAtomId == current)))
            {
                var neighbor = bond.StartAtomId == current ? bond.EndAtomId : bond.StartAtomId;
                if (found.Add(neighbor))
                    queue.Enqueue(neighbor);
            }
        }
        return found;
    }

    public static Molecule Copy(ChemicalDocument document, IReadOnlySet<Guid> ids)
    {
        var result = new Molecule();
        foreach (var source in document.Molecules)
        {
            foreach (var atom in source.Atoms.Where(atom => ids.Contains(atom.Id)))
                result.AddAtom(atom.DeepClone());
            foreach (var bond in source.Bonds.Where(bond => ids.Contains(bond.StartAtomId) && ids.Contains(bond.EndAtomId)))
                result.AddBond(bond.DeepClone());
            foreach (var ring in source.Rings.Where(ring => ring.AtomIds.All(ids.Contains)))
                result.AddRing(new Ring(ring.Id, ring.Template, ring.AtomIds));
            source.CopyAnnotationsTo(result, result.Atoms.ToDictionary(atom => atom.Id, atom => atom.Id),
                result.Bonds.ToDictionary(bond => bond.Id, bond => bond.Id), result.Rings.ToDictionary(ring => ring.Id, ring => ring.Id), false);
        }
        return result;
    }

    public static Point2D Translate(Point2D point, Point2D delta) => new(point.X + delta.X, point.Y + delta.Y);
}
