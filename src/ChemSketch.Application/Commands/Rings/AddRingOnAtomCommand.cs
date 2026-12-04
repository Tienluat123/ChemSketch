using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Rings;

public sealed class AddRingOnAtomCommand : IDocumentCommand
{
    private readonly Guid atomId;
    private readonly Point2D direction;
    private readonly int size;
    private readonly RingTemplate template;
    private readonly double rotation;
    public AddRingOnAtomCommand(Guid atomId, Point2D directionPoint, int ringSize = 6,
        RingTemplate template = RingTemplate.Polygon, double rotation = 0)
    {
        RingTemplateGeometry.Validate(ringSize, template, rotation);
        this.atomId = atomId;
        direction = directionPoint;
        size = ringSize;
        this.template = template;
        this.rotation = rotation;
    }
    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules.FirstOrDefault(molecule => molecule.ContainsAtom(atomId))
            ?? throw new InvalidOperationException("The atom does not belong to the document.");
        var anchor = molecule.Atoms.First(atom => atom.Id == atomId);
        RingBuilder.Add(molecule, RingTemplateGeometry.OnAtom(anchor.Position, direction, size, template, rotation), [anchor], template);
    }
}
