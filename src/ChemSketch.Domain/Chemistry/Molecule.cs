using ChemSketch.Domain.Geometry;

namespace ChemSketch.Domain.Chemistry;

public sealed partial class Molecule
{
    private readonly List<Atom> atoms = new();
    private readonly List<Bond> bonds = new();
    private readonly List<Ring> rings = new();

    public IReadOnlyList<Atom> Atoms => atoms;
    public IReadOnlyList<Bond> Bonds => bonds;
    public IReadOnlyList<Ring> Rings => rings;

    public void AddRing(Ring ring)
    {
        if (!Enum.IsDefined(ring.Template) || ring.AtomIds.Count is < 3 or > 24
            || (RingTemplateCatalog.Get(ring.Template).Size is int required && ring.AtomIds.Count != required)
            || ring.AtomIds.Distinct().Count() != ring.AtomIds.Count
            || rings.Any(existing => existing.Id == ring.Id))
            throw new ArgumentException("Invalid ring data.");
        for (var index = 0; index < ring.AtomIds.Count; index++)
            if (!bonds.Any(bond => Connects(bond, ring.AtomIds[index], ring.AtomIds[(index + 1) % ring.AtomIds.Count])))
                throw new ArgumentException("Every ring edge must have a bond.");
        rings.Add(ring);
    }

    public Atom AddAtom(Element element, Point2D position, int charge = 0)
    {
        var atom = new Atom(Guid.NewGuid(), element, position, charge);
        AddAtom(atom);
        return atom;
    }

    public void AddAtom(Atom atom)
    {
        ArgumentNullException.ThrowIfNull(atom);
        if (ContainsAtom(atom.Id))
        {
            throw new InvalidOperationException("An atom with this ID already belongs to the molecule.");
        }

        atoms.Add(atom);
    }

    public Bond AddBond(Guid startAtomId, Guid endAtomId, BondOrder order = BondOrder.Single)
    {
        var bond = new Bond(Guid.NewGuid(), startAtomId, endAtomId, order);
        AddBond(bond);
        return bond;
    }

    public void AddBond(Bond bond)
    {
        ArgumentNullException.ThrowIfNull(bond);
        if (bond.StartAtomId == bond.EndAtomId)
        {
            throw new ArgumentException("A bond must connect two different atoms.", nameof(bond));
        }

        if (!ContainsAtom(bond.StartAtomId) || !ContainsAtom(bond.EndAtomId))
        {
            throw new InvalidOperationException("Both atoms must belong to the molecule.");
        }

        if (ContainsBond(bond.Id))
        {
            throw new InvalidOperationException("A bond with this ID already belongs to the molecule.");
        }

        if (bonds.Any(existing => Connects(existing, bond.StartAtomId, bond.EndAtomId)))
        {
            throw new InvalidOperationException("The bond already exists.");
        }

        bonds.Add(bond);
    }

    public bool ContainsAtom(Guid atomId) => atoms.Any(atom => atom.Id == atomId);

    public bool ContainsBond(Guid bondId) => bonds.Any(bond => bond.Id == bondId);

    public void RemoveAtom(Guid atomId)
    {
        var atom = atoms.FirstOrDefault(candidate => candidate.Id == atomId);
        if (atom is null)
        {
            throw new InvalidOperationException("The atom does not belong to the molecule.");
        }

        rings.RemoveAll(ring => ring.AtomIds.Contains(atomId));
        bonds.RemoveAll(bond => bond.StartAtomId == atomId || bond.EndAtomId == atomId);
        atoms.Remove(atom);
        CleanAnnotations(atomId);
    }

    public void RemoveBond(Guid bondId)
    {
        var bond = bonds.FirstOrDefault(candidate => candidate.Id == bondId);
        if (bond is null)
        {
            throw new InvalidOperationException("The bond does not belong to the molecule.");
        }

        rings.RemoveAll(ring => Enumerable.Range(0, ring.AtomIds.Count).Any(index =>
            Connects(bond, ring.AtomIds[index], ring.AtomIds[(index + 1) % ring.AtomIds.Count])));
        bonds.Remove(bond);
        groups.RemoveAll(group => group.AtomIds.Contains(bond.StartAtomId) && group.AtomIds.Contains(bond.EndAtomId));
        CleanAnnotations();
    }

    public Molecule DeepClone()
    {
        var clone = new Molecule();
        foreach (var atom in atoms)
        {
            clone.atoms.Add(atom.DeepClone());
        }

        foreach (var bond in bonds)
        {
            clone.bonds.Add(bond.DeepClone());
        }

        foreach (var ring in rings)
            clone.rings.Add(new Ring(ring.Id, ring.Template, ring.AtomIds));

        CopyAnnotationsTo(clone, atoms.ToDictionary(atom => atom.Id, atom => atom.Id),
            bonds.ToDictionary(bond => bond.Id, bond => bond.Id), rings.ToDictionary(ring => ring.Id, ring => ring.Id), false);
        return clone;
    }

    private static bool Connects(Bond bond, Guid firstAtomId, Guid secondAtomId)
    {
        return (bond.StartAtomId == firstAtomId && bond.EndAtomId == secondAtomId)
            || (bond.StartAtomId == secondAtomId && bond.EndAtomId == firstAtomId);
    }
}
