using ChemSketch.Application.Documents;

namespace ChemSketch.Application.Commands.Groups;

public sealed class SetGroupExpandedCommand(Guid groupId, bool expanded) : IDocumentCommand
{
    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules.FirstOrDefault(candidate => candidate.Groups.Any(group => group.Id == groupId))
            ?? throw new InvalidOperationException("The chemical group no longer exists.");
        var group = molecule.Groups.First(group => group.Id == groupId);
        molecule.SetGroup(group with
        {
            Collapsed = !expanded
        });
    }
}
