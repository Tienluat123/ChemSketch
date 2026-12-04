using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Atoms;

public sealed class ChangeAtomElementCommand : IDocumentCommand
{
    private readonly Guid atomId;
    private readonly Element element;

    public ChangeAtomElementCommand(Guid atomId, Element element)
    {
        this.atomId = atomId;
        this.element = element;
    }

    public void Execute(DocumentSession session)
    {
        var atom = session.Document.Molecules.SelectMany(molecule => molecule.Atoms)
            .FirstOrDefault(candidate => candidate.Id == atomId)
            ?? throw new InvalidOperationException("The atom does not belong to the document.");
        session.Document.Molecules.First(molecule => molecule.ContainsAtom(atomId)).ForgetGroupsContaining(atomId);
        atom.Element = element;
        atom.Notation = new AtomNotation();
    }
}
