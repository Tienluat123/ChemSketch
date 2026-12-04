using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Domain.Geometry;

public static class FunctionalGroupFactory
{
    public static Molecule Create(FunctionalGroupKind kind, Point2D position, double rotation = 0)
    {
        var info = FunctionalGroupCatalog.Get(kind);
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y) || !double.IsFinite(rotation))
        {
            throw new ArgumentException("Invalid functional group placement.");
        }

        var builder = new GroupBuilder(position, rotation);
        builder.Build(kind);
        var atoms = builder.Molecule.Atoms;
        // Internal carbons use skeletal notation when the group is expanded.
        foreach (var atom in atoms.Skip(1).Where(atom => atom.Element == Element.Carbon))
        {
            atom.Notation = atom.Notation with { HydrogenCount = null };
        }
        builder.Molecule.SetGroup(new ChemicalGroup(Guid.NewGuid(), info.Alias.TrimEnd('⁺', '⁻'), atoms[0].Id,
            atoms.Select(atom => atom.Id).ToArray()));
        return builder.Molecule;
    }

    private sealed class GroupBuilder(Point2D origin, double rotation)
    {
        private readonly Dictionary<Guid, Point2D> localPositions = new();
        public Molecule Molecule { get; } = new();

        private Atom Add(Element element, double x, double y, int? hydrogens = 0, int charge = 0)
        {
            var position = new Point2D(origin.X + x * Math.Cos(rotation) - y * Math.Sin(rotation),
                origin.Y + x * Math.Sin(rotation) + y * Math.Cos(rotation));
            var atom = new Atom(Guid.NewGuid(), element, position, charge,
                notation: new AtomNotation { HydrogenCount = hydrogens });
            Molecule.AddAtom(atom);
            localPositions.Add(atom.Id, new(x, y));
            return atom;
        }

        private Atom Leaf(Atom parent, Element element, double x, double y, int? hydrogens = 0,
            BondOrder order = BondOrder.Single, int charge = 0)
        {
            var origin = localPositions[parent.Id];
            var atom = Add(element, origin.X + x, origin.Y + y, hydrogens, charge);
            Molecule.AddBond(parent.Id, atom.Id, order);
            return atom;
        }

        private Atom Methyl(Atom parent, double x = 72, double y = 0) => Leaf(parent, Element.Carbon, x, y, 3);

        private void Chain(Atom anchor, int length)
        {
            var current = anchor;
            for (var index = 0; index < length; index++)
            {
                current = Leaf(current, Element.Carbon, 36 * Math.Sqrt(3), index % 2 == 0 ? 36 : -36,
                    index == length - 1 ? 3 : 2);
            }
        }

        private void IsopropylBranches(Atom anchor)
        {
            Methyl(anchor, 36, -36 * Math.Sqrt(3));
            Methyl(anchor, 36, 36 * Math.Sqrt(3));
        }

        private void TertButylBranches(Atom anchor)
        {
            Methyl(anchor);
            Methyl(anchor, 0, -72);
            Methyl(anchor, 0, 72);
        }

        private Atom Phenyl(Atom? parent = null, bool paraMethyl = false)
        {
            var anchor = parent is null ? new Point2D(0, 0)
                : new Point2D(localPositions[parent.Id].X + 72, localPositions[parent.Id].Y);
            var vertices = RingGeometry.CreateVerticesOnAtom(anchor, new(anchor.X + 72, anchor.Y));
            var ringAtoms = vertices.Select((point, index) => Add(Element.Carbon, point.X, point.Y,
                index == 0 || index == 3 && paraMethyl ? 0 : 1)).ToArray();
            for (var index = 0; index < ringAtoms.Length; index++)
            {
                Molecule.AddBond(ringAtoms[index].Id, ringAtoms[(index + 1) % ringAtoms.Length].Id, BondOrder.Aromatic);
            }
            Molecule.AddRing(new Ring(Guid.NewGuid(), RingTemplate.Aromatic, ringAtoms.Select(atom => atom.Id)));
            if (parent is not null)
            {
                Molecule.AddBond(parent.Id, ringAtoms[0].Id);
            }
            if (paraMethyl)
            {
                Methyl(ringAtoms[3]);
            }
            return ringAtoms[0];
        }

        private void Carbonyl(FunctionalGroupKind kind)
        {
            var anchor = Add(Element.Carbon, 0, 0, kind == FunctionalGroupKind.CHO ? 1 : 0);
            Leaf(anchor, Element.Oxygen, 0, -72, order: BondOrder.Double);
            switch (kind)
            {
                case FunctionalGroupKind.CHO:
                    break;
                case FunctionalGroupKind.Ac:
                    Methyl(anchor);
                    break;
                case FunctionalGroupKind.Bz:
                    Phenyl(anchor);
                    break;
                case FunctionalGroupKind.CONH2:
                    Leaf(anchor, Element.Nitrogen, 72, 0, 2);
                    break;
                case FunctionalGroupKind.COCl:
                    Leaf(anchor, Element.Chlorine, 72, 0);
                    break;
                case FunctionalGroupKind.COOMinus:
                    Leaf(anchor, Element.Oxygen, 72, 0, charge: -1);
                    break;
                default:
                    var oxygen = Leaf(anchor, Element.Oxygen, 72, 0, kind == FunctionalGroupKind.COOH ? 1 : 0);
                    if (kind == FunctionalGroupKind.COOMe)
                        Methyl(oxygen);
                    else if (kind == FunctionalGroupKind.COOEt)
                        Chain(oxygen, 2);
                    else if (kind == FunctionalGroupKind.Boc)
                        TertButylBranches(Leaf(oxygen, Element.Carbon, 72, 0));
                    else if (kind == FunctionalGroupKind.Cbz)
                        Phenyl(Leaf(oxygen, Element.Carbon, 72, 0, 2));
                    break;
            }
        }

        private void Sulfonyl(Atom anchor, FunctionalGroupKind kind)
        {
            Leaf(anchor, Element.Oxygen, 0, -72, order: BondOrder.Double);
            Leaf(anchor, Element.Oxygen, 0, 72, order: BondOrder.Double);
            if (kind is FunctionalGroupKind.Ts or FunctionalGroupKind.OTs)
                Phenyl(anchor, paraMethyl: true);
            else if (kind == FunctionalGroupKind.SO3H)
                Leaf(anchor, Element.Oxygen, 72, 0, 1);
            else if (kind == FunctionalGroupKind.SO3Minus)
                Leaf(anchor, Element.Oxygen, 72, 0, charge: -1);
            else if (kind == FunctionalGroupKind.SO2NH2)
                Leaf(anchor, Element.Nitrogen, 72, 0, 2);
            else
                Methyl(anchor);
        }

        private void Halomethyl(Atom anchor, Element halogen)
        {
            Leaf(anchor, halogen, 72, 0);
            Leaf(anchor, halogen, 0, -72);
            Leaf(anchor, halogen, 0, 72);
        }

        public void Build(FunctionalGroupKind kind)
        {
            switch (kind)
            {
                case FunctionalGroupKind.Me:
                    Add(Element.Carbon, 0, 0, 3);
                    break;
                case FunctionalGroupKind.Et:
                case FunctionalGroupKind.NPr:
                case FunctionalGroupKind.NBu:
                    Chain(Add(Element.Carbon, 0, 0, 2), kind == FunctionalGroupKind.Et ? 1 : kind == FunctionalGroupKind.NPr ? 2 : 3);
                    break;
                case FunctionalGroupKind.IPr:
                    IsopropylBranches(Add(Element.Carbon, 0, 0, 1));
                    break;
                case FunctionalGroupKind.IBu:
                    IsopropylBranches(Leaf(Add(Element.Carbon, 0, 0, 2), Element.Carbon, 72, 0, 1));
                    break;
                case FunctionalGroupKind.SBu:
                    var secondary = Add(Element.Carbon, 0, 0, 1);
                    Methyl(secondary, 36, -36 * Math.Sqrt(3));
                    Methyl(Leaf(secondary, Element.Carbon, 36, 36 * Math.Sqrt(3), 2));
                    break;
                case FunctionalGroupKind.TBu:
                    TertButylBranches(Add(Element.Carbon, 0, 0));
                    break;
                case FunctionalGroupKind.Ph:
                    Phenyl();
                    break;
                case FunctionalGroupKind.Bn:
                    Phenyl(Add(Element.Carbon, 0, 0, 2));
                    break;
                case FunctionalGroupKind.Vinyl:
                    Leaf(Add(Element.Carbon, 0, 0, 1), Element.Carbon, 72, 0, 2, BondOrder.Double);
                    break;
                case FunctionalGroupKind.Ethynyl:
                    Leaf(Add(Element.Carbon, 0, 0), Element.Carbon, 72, 0, 1, BondOrder.Triple);
                    break;
                case FunctionalGroupKind.OH:
                    Add(Element.Oxygen, 0, 0, 1);
                    break;
                case FunctionalGroupKind.OMe:
                    Methyl(Add(Element.Oxygen, 0, 0));
                    break;
                case FunctionalGroupKind.OEt:
                    Chain(Add(Element.Oxygen, 0, 0), 2);
                    break;
                case FunctionalGroupKind.OiPr:
                    IsopropylBranches(Leaf(Add(Element.Oxygen, 0, 0), Element.Carbon, 72, 0, 1));
                    break;
                case FunctionalGroupKind.OtBu:
                    TertButylBranches(Leaf(Add(Element.Oxygen, 0, 0), Element.Carbon, 72, 0));
                    break;
                case FunctionalGroupKind.OPh:
                    Phenyl(Add(Element.Oxygen, 0, 0));
                    break;
                case FunctionalGroupKind.OBn:
                    Phenyl(Leaf(Add(Element.Oxygen, 0, 0), Element.Carbon, 72, 0, 2));
                    break;
                case FunctionalGroupKind.OAc:
                    var acetyl = Leaf(Add(Element.Oxygen, 0, 0), Element.Carbon, 72, 0);
                    Leaf(acetyl, Element.Oxygen, 0, -72, order: BondOrder.Double);
                    Methyl(acetyl);
                    break;
                case FunctionalGroupKind.COOH:
                case FunctionalGroupKind.Ac:
                case FunctionalGroupKind.Bz:
                case FunctionalGroupKind.CHO:
                case FunctionalGroupKind.COOMe:
                case FunctionalGroupKind.COOEt:
                case FunctionalGroupKind.CONH2:
                case FunctionalGroupKind.COCl:
                case FunctionalGroupKind.COOMinus:
                case FunctionalGroupKind.Boc:
                case FunctionalGroupKind.Cbz:
                    Carbonyl(kind);
                    break;
                case FunctionalGroupKind.NH2:
                    Add(Element.Nitrogen, 0, 0, 2);
                    break;
                case FunctionalGroupKind.NHMe:
                    Methyl(Add(Element.Nitrogen, 0, 0, 1));
                    break;
                case FunctionalGroupKind.NMe2:
                    IsopropylBranches(Add(Element.Nitrogen, 0, 0));
                    break;
                case FunctionalGroupKind.NH3Plus:
                    Add(Element.Nitrogen, 0, 0, 3, 1);
                    break;
                case FunctionalGroupKind.NMe3Plus:
                    TertButylBranches(Add(Element.Nitrogen, 0, 0, 0, 1));
                    break;
                case FunctionalGroupKind.CN:
                    Leaf(Add(Element.Carbon, 0, 0), Element.Nitrogen, 72, 0, order: BondOrder.Triple);
                    break;
                case FunctionalGroupKind.NO2:
                    var nitro = Add(Element.Nitrogen, 0, 0, 0, 1);
                    Leaf(nitro, Element.Oxygen, 36, -36 * Math.Sqrt(3), order: BondOrder.Double);
                    Leaf(nitro, Element.Oxygen, 36, 36 * Math.Sqrt(3), charge: -1);
                    break;
                case FunctionalGroupKind.N3:
                    var central = Leaf(Add(Element.Nitrogen, 0, 0), Element.Nitrogen, 72, 0, order: BondOrder.Double, charge: 1);
                    Leaf(central, Element.Nitrogen, 72, 0, order: BondOrder.Double, charge: -1);
                    break;
                case FunctionalGroupKind.SH:
                    Add(Element.Sulfur, 0, 0, 1);
                    break;
                case FunctionalGroupKind.SMe:
                    Methyl(Add(Element.Sulfur, 0, 0));
                    break;
                case FunctionalGroupKind.SO3H:
                case FunctionalGroupKind.SO3Minus:
                case FunctionalGroupKind.SO2Me:
                case FunctionalGroupKind.SO2NH2:
                case FunctionalGroupKind.Ms:
                case FunctionalGroupKind.Ts:
                    Sulfonyl(Add(Element.Sulfur, 0, 0), kind);
                    break;
                case FunctionalGroupKind.OMs:
                case FunctionalGroupKind.OTs:
                    Sulfonyl(Leaf(Add(Element.Oxygen, 0, 0), Element.Sulfur, 72, 0), kind);
                    break;
                case FunctionalGroupKind.CF3:
                case FunctionalGroupKind.CCl3:
                    Halomethyl(Add(Element.Carbon, 0, 0), kind == FunctionalGroupKind.CF3 ? Element.Fluorine : Element.Chlorine);
                    break;
                case FunctionalGroupKind.OCF3:
                    Halomethyl(Leaf(Add(Element.Oxygen, 0, 0), Element.Carbon, 72, 0), Element.Fluorine);
                    break;
                case FunctionalGroupKind.TMS:
                    TertButylBranches(Add(ElementCatalog.Find("Si")!.Value, 0, 0));
                    break;
                case FunctionalGroupKind.TBS:
                    var silicon = Add(ElementCatalog.Find("Si")!.Value, 0, 0);
                    Methyl(silicon, 0, -72);
                    Methyl(silicon, 0, 72);
                    TertButylBranches(Leaf(silicon, Element.Carbon, 72, 0));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
