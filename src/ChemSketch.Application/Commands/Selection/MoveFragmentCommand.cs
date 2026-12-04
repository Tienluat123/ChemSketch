using ChemSketch.Application.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Selection;

public sealed class MoveFragmentCommand(IEnumerable<Guid> atomIds, Point2D delta) : IDocumentCommand
{
    private readonly HashSet<Guid> ids = atomIds.ToHashSet();
    public void Execute(DocumentSession session)
    {
        if (!double.IsFinite(delta.X) || !double.IsFinite(delta.Y))
            throw new ArgumentException("Invalid movement.");
        var atoms = session.Document.Molecules.SelectMany(molecule => molecule.Atoms).Where(atom => ids.Contains(atom.Id)).ToArray();
        if (atoms.Length != ids.Count)
            throw new InvalidOperationException("A selected atom no longer exists.");
        foreach (var atom in atoms)
            atom.Position = MolecularGraph.Translate(atom.Position, delta);
    }
}
