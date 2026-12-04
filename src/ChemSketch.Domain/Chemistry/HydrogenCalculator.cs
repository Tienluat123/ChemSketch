namespace ChemSketch.Domain.Chemistry;

/// <summary>Conservative local valence rules, with a per-atom explicit override.</summary>
public static class HydrogenCalculator
{
    public static int Count(Molecule molecule, Atom atom)
    {
        if (atom.Notation.LabelKind != AtomLabelKind.Element)
            return 0;
        if (atom.Notation.HydrogenCount is int count)
            return count;
        var occupied = molecule.Bonds.Where(bond => bond.Kind == BondKind.Covalent
            && (bond.StartAtomId == atom.Id || bond.EndAtomId == atom.Id))
            .Sum(bond => bond.Order == BondOrder.Aromatic ? 1.5 : (double)bond.Order);
        occupied += atom.Notation.RadicalElectrons;
        int[] valences = atom.Element.Symbol switch
        {
            "C" or "Si" => atom.Charge == 0 ? [4] : Math.Abs(atom.Charge) == 1 ? [3] : [],
            "N" => atom.Charge switch { 0 => [3], 1 => [4], -1 => [2], _ => [] },
            "O" => atom.Charge switch { 0 => [2], 1 => [3], -1 => [1], _ => [] },
            "B" => atom.Charge switch { 0 => [3], -1 => [4], 1 => [2], _ => [] },
            "P" => atom.Charge == 0 ? [3, 5] : [],
            "S" => atom.Charge == 0 ? [2, 4, 6] : [],
            "F" or "Cl" or "Br" or "I" => atom.Charge == 0 ? [1] : [],
            _ => []
        };
        var valence = valences.FirstOrDefault(value => value >= occupied);
        return valence == 0 ? 0 : Math.Max(0, (int)Math.Floor(valence - occupied + .0001));
    }
}
