using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Rings;

public sealed class AddRingOnBondCommand : IDocumentCommand
{
    private readonly Guid bondId;
    private readonly Point2D side;
    private readonly int size;
    private readonly RingTemplate template;
    public AddRingOnBondCommand(Guid bondId, Point2D sidePoint, int ringSize = 6, RingTemplate template = RingTemplate.Polygon)
    {
        RingTemplateGeometry.Validate(ringSize, template, 0);
        this.bondId = bondId;
        side = sidePoint;
        size = ringSize;
        this.template = template;
    }
    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules.FirstOrDefault(molecule => molecule.ContainsBond(bondId))
            ?? throw new InvalidOperationException("The bond does not belong to the document.");
        var bond = molecule.Bonds.First(bond => bond.Id == bondId);
        if (bond.Kind != BondKind.Covalent || bond.Order == BondOrder.Triple || bond.Style != BondStyle.Plain
            || (bond.Order == BondOrder.Aromatic && template != RingTemplate.Aromatic))
            throw new InvalidOperationException("Choose a compatible plain single, double or aromatic bond.");
        var start = molecule.Atoms.First(atom => atom.Id == bond.StartAtomId);
        var end = molecule.Atoms.First(atom => atom.Id == bond.EndAtomId);
        RingBuilder.Add(molecule, RingTemplateGeometry.OnBond(start.Position, end.Position, side, size, template), [start, end], template, bond);
    }
}
