using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Layout;

public sealed class ArrangeDrawingCommand(IReadOnlyList<LayoutMove> moves) : IDocumentCommand
{
    public void Execute(DocumentSession session)
    {
        var atoms = session.Document.Molecules.SelectMany(molecule => molecule.Atoms).ToDictionary(atom => atom.Id);
        var items = session.Document.DiagramItems.ToDictionary(item => item.Id);
        var movedIds = new HashSet<Guid>();
        var movedItems = new HashSet<Guid>();
        foreach (var move in moves)
        {
            if (!double.IsFinite(move.Offset.X + move.Offset.Y) || move.AtomIds.Any(id => !atoms.ContainsKey(id) || !movedIds.Add(id))
                || move.DiagramId is Guid diagramId && (!items.ContainsKey(diagramId) || !movedItems.Add(diagramId)))
                throw new ArgumentException("The layout selection is no longer valid.");
            var ids = move.AtomIds.ToHashSet();
            if (session.Document.Molecules.SelectMany(molecule => molecule.Bonds).Any(bond => bond.IsStructural && ids.Contains(bond.StartAtomId) != ids.Contains(bond.EndAtomId)))
                throw new ArgumentException("Arrange complete connected structures.");
        }
        foreach (var move in moves)
        {
            foreach (var atomId in move.AtomIds)
                atoms[atomId].Position = MolecularGraph.Translate(atoms[atomId].Position, move.Offset);
            if (move.DiagramId is Guid id)
            {
                items[id].Start = MolecularGraph.Translate(items[id].Start, move.Offset);
                items[id].End = MolecularGraph.Translate(items[id].End, move.Offset);
            }
        }
    }
}
