using System.Linq;
using Avalonia;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Input;

public static class RingPlacementResolver
{
    public static RingPlacement Resolve(ChemicalDocument? document, Point point, int ringSize,
        RingTemplate template = RingTemplate.Polygon, double rotation = 0)
    {
        var position = new Point2D(point.X, point.Y);
        var atom = MoleculeHitTester.FindAtom(document, point);
        if (atom is not null)
        {
            var vertices = RingTemplateGeometry.OnAtom(atom.Position, position, ringSize, template, rotation);
            return new RingPlacement(position, null, atom.Id, vertices, [atom], Template: template, Rotation: rotation);
        }

        var bond = MoleculeHitTester.FindBond(document, point);
        if (document is not null && bond is not null && bond.Style == BondStyle.Plain && bond.Kind == BondKind.Covalent
            && (bond.Order is BondOrder.Single or BondOrder.Double || bond.Order == BondOrder.Aromatic && template == RingTemplate.Aromatic))
        {
            var molecule = document.Molecules.First(candidate => candidate.ContainsBond(bond.Id));
            var startAtom = molecule.Atoms.First(atom => atom.Id == bond.StartAtomId);
            var endAtom = molecule.Atoms.First(atom => atom.Id == bond.EndAtomId);
            var vertices = RingTemplateGeometry.OnBond(startAtom.Position, endAtom.Position, position, ringSize, template);
            return new RingPlacement(position, bond.Id, null, vertices, [startAtom, endAtom], Template: template, Rotation: rotation);
        }

        return new RingPlacement(position, null, null, RingTemplateGeometry.Create(position, ringSize, template, rotation), [], Template: template, Rotation: rotation);
    }
}
