using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Rings;

internal static class RingBuilder
{
    public static void Add(Molecule molecule, Point2D[] positions, Atom[] shared, RingTemplate template, Bond? sharedBond = null)
    {
        var atoms = new Atom[positions.Length];
        for (var index = 0; index < atoms.Length; index++)
            atoms[index] = index < shared.Length ? shared[index] : molecule.AddAtom(Element.Carbon, positions[index]);
        var firstDouble = sharedBond?.Order != BondOrder.Single;
        for (var index = 0; index < atoms.Length; index++)
        {
            var order = template switch
            {
                RingTemplate.Aromatic => BondOrder.Aromatic,
                RingTemplate.Benzene => (index % 2 == (firstDouble ? 0 : 1)) ? BondOrder.Double : BondOrder.Single,
                _ => BondOrder.Single
            };
            if (index == 0 && sharedBond is not null)
            {
                if (template == RingTemplate.Aromatic)
                    sharedBond.Order = BondOrder.Aromatic;
                continue;
            }
            molecule.AddBond(atoms[index].Id, atoms[(index + 1) % atoms.Length].Id, order).Style
                = RingTemplateCatalog.EdgeStyle(template, index);
        }
        molecule.AddRing(new Ring(Guid.NewGuid(), template, atoms.Select(atom => atom.Id)));
        if (template == RingTemplate.Norbornane)
        {
            var bridge = molecule.AddAtom(Element.Carbon, RingTemplateGeometry.BridgePosition(positions));
            molecule.AddBond(atoms[0].Id, bridge.Id).Style = BondStyle.Bold;
            molecule.AddBond(bridge.Id, atoms[3].Id).Style = BondStyle.Bold;
        }
    }
}
