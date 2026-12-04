using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Atoms;

public sealed class SetAtomNotationCommand : IDocumentCommand
{
    private readonly Guid atomId;
    private readonly int charge;
    private readonly AtomNotation notation;
    private readonly Element? element;
    public SetAtomNotationCommand(Guid atomId, int charge, AtomNotation notation, Element? element = null)
    {
        this.atomId = atomId;
        this.charge = charge;
        this.notation = notation;
        this.element = element;
    }
    public void Execute(DocumentSession session)
    {
        var atom = session.Document.Molecules.SelectMany(molecule => molecule.Atoms)
            .FirstOrDefault(candidate => candidate.Id == atomId)
            ?? throw new InvalidOperationException("The atom no longer exists.");
        notation.Validate(element ?? atom.Element);
        var molecule = session.Document.Molecules.First(candidate => candidate.ContainsAtom(atomId));
        if (element.HasValue && element.Value != atom.Element)
            molecule.ForgetGroupsContaining(atomId);
        else
        foreach (var group in molecule.Groups.Where(group => group.AtomIds.Contains(atomId)).ToArray())
            molecule.SetGroup(group with
            {
                Collapsed = false
            });
        if (element.HasValue)
            atom.Element = element.Value;
        atom.Charge = charge;
        atom.Notation = notation;
    }
}
