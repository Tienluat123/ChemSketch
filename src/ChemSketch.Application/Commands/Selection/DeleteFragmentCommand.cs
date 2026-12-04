using ChemSketch.Application.Documents;

namespace ChemSketch.Application.Commands.Selection;

public sealed class DeleteFragmentCommand(IEnumerable<Guid> atomIds) : IDocumentCommand
{
    private readonly Guid[] ids = atomIds.ToArray();
    public void Execute(DocumentSession session)
    {
        foreach (var id in ids)
        {
            var molecule = session.Document.Molecules.FirstOrDefault(molecule => molecule.ContainsAtom(id))
                ?? throw new InvalidOperationException("A selected atom no longer exists.");
            molecule.RemoveAtom(id);
        }
    }
}
