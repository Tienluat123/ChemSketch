using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Atoms;

public sealed class AddAtomCommand : IDocumentCommand
{
    private readonly Element element;
    private readonly Point2D position;

    public AddAtomCommand(Element element, Point2D position)
    {
        this.element = element;
        this.position = position;
    }

    public Atom? CreatedAtom
    {
        get; private set;
    }

    public void Execute(DocumentSession session)
    {
        var molecule = session.GetOrCreateActiveMolecule();
        CreatedAtom = molecule.AddAtom(element, position);
    }
}
