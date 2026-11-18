using ChemSketch.Domain.Geometry;

namespace ChemSketch.Domain.Chemistry;

public sealed class Molecule
{
    private readonly List<Atom> atoms = new();
    private readonly List<Bond> bonds = new();

    public IReadOnlyList<Atom> Atoms => atoms;
    public IReadOnlyList<Bond> Bonds => bonds;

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

        bonds.RemoveAll(bond => bond.StartAtomId == atomId || bond.EndAtomId == atomId);
        atoms.Remove(atom);
    }

    public void RemoveBond(Guid bondId)
    {
        var bond = bonds.FirstOrDefault(candidate => candidate.Id == bondId);
        if (bond is null)
        {
            throw new InvalidOperationException("The bond does not belong to the molecule.");
        }

        bonds.Remove(bond);
    }

    public Molecule DeepClone()
    {
        var clone = new Molecule();
        foreach (var atom in atoms)
        {
            clone.atoms.Add(new Atom(atom.Id, atom.Element, atom.Position, atom.Charge));
        }

        foreach (var bond in bonds)
        {
            clone.bonds.Add(new Bond(bond.Id, bond.StartAtomId, bond.EndAtomId, bond.Order));
        }

        return clone;
    }

    private static bool Connects(Bond bond, Guid firstAtomId, Guid secondAtomId)
    {
        return (bond.StartAtomId == firstAtomId && bond.EndAtomId == secondAtomId)
            || (bond.StartAtomId == secondAtomId && bond.EndAtomId == firstAtomId);
    }
}
