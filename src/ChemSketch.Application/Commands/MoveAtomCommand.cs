using System.Linq;
using ChemSketch.Application.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands;

public sealed class MoveAtomCommand : IDocumentCommand
{
    private readonly Guid atomId;
    private readonly Point2D position;

    public MoveAtomCommand(Guid atomId, Point2D position)
    {
        this.atomId = atomId;
        this.position = position;
    }

    public void Execute(DocumentSession session)
    {
        var atom = session.Document.Molecules
            .SelectMany(molecule => molecule.Atoms)
            .FirstOrDefault(candidate => candidate.Id == atomId);

        if (atom is null)
        {
            throw new InvalidOperationException("The atom does not belong to the document.");
        }

        atom.Position = position;
    }
}
