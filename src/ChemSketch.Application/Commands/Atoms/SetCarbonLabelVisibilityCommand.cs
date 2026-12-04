using ChemSketch.Application.Documents;

namespace ChemSketch.Application.Commands.Atoms;

public sealed class SetCarbonLabelVisibilityCommand : IDocumentCommand
{
    private readonly Guid atomId;
    private readonly bool showLabel;

    public SetCarbonLabelVisibilityCommand(Guid atomId, bool showLabel)
    {
        this.atomId = atomId;
        this.showLabel = showLabel;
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

        if (atom.Element.Symbol != "C" || atom.Charge != 0)
        {
            throw new InvalidOperationException("Only neutral carbon labels can be changed.");
        }

        atom.ShowCarbonLabel = showLabel;
    }
}
