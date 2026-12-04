using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Groups;

public sealed class SetBracketCommand(ChemicalBracket bracket, bool remove = false) : IDocumentCommand
{
    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules.FirstOrDefault(candidate => bracket.AtomIds.All(candidate.ContainsAtom))
            ?? throw new InvalidOperationException("Select atoms in one structure for the bracket.");
        if (remove)
            molecule.RemoveBracket(bracket.Id);
        else
            molecule.SetBracket(bracket);
    }
}
