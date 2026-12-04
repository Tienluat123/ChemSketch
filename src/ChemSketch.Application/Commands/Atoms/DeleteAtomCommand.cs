using ChemSketch.Application.Documents;

namespace ChemSketch.Application.Commands.Atoms;

public sealed class DeleteAtomCommand : IDocumentCommand
{
    private readonly Guid atomId;

    public DeleteAtomCommand(Guid atomId)
    {
        this.atomId = atomId;
    }

    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules
            .FirstOrDefault(candidate => candidate.ContainsAtom(atomId));
        if (molecule is null)
        {
            throw new InvalidOperationException("The atom does not belong to the document.");
        }

        molecule.RemoveAtom(atomId);
    }
}
