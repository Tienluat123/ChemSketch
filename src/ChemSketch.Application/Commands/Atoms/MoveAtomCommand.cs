using System.Linq;
using ChemSketch.Application.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Atoms;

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

        var molecule = session.Document.Molecules.First(candidate => candidate.ContainsAtom(atomId));
        var delta = new Point2D(position.X - atom.Position.X, position.Y - atom.Position.Y);
        foreach (var id in molecule.CoupledAtoms(atomId))
        {
            var member = molecule.Atoms.First(candidate => candidate.Id == id);
            member.Position = MolecularGraph.Translate(member.Position, delta);
        }
    }
}
