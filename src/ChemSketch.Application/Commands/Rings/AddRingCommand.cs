using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Rings;

public sealed class AddRingCommand : IDocumentCommand
{
    private readonly Point2D[] positions;
    private readonly RingTemplate template;
    public AddRingCommand(Point2D center, int ringSize = 6, RingTemplate template = RingTemplate.Polygon, double rotation = 0)
    {
        positions = RingTemplateGeometry.Create(center, ringSize, template, rotation);
        this.template = template;
    }
    public void Execute(DocumentSession session) => RingBuilder.Add(session.GetOrCreateActiveMolecule(), positions, [], template);
}
