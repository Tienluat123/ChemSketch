using ChemSketch.Application.Documents;

namespace ChemSketch.Application.Commands.Bonds;

public sealed class DeleteBondCommand : IDocumentCommand
{
    private readonly Guid bondId;

    public DeleteBondCommand(Guid bondId)
    {
        this.bondId = bondId;
    }

    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules
            .FirstOrDefault(candidate => candidate.ContainsBond(bondId));
        if (molecule is null)
        {
            throw new InvalidOperationException("The bond does not belong to the document.");
        }

        molecule.RemoveBond(bondId);
    }
}
