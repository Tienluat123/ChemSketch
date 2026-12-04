using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Projections;

public sealed class AddProjectionCommand : IDocumentCommand
{
    private readonly Molecule drawing;
    public IReadOnlySet<Guid> CreatedAtomIds => drawing.Atoms.Select(atom => atom.Id).ToHashSet();
    public AddProjectionCommand(ProjectionKind kind, Point2D center, double rotation = 0) => drawing = ProjectionFactory.Create(kind, center, rotation);
    public void Execute(DocumentSession session)
    {
        var target = session.GetOrCreateActiveMolecule();
        foreach (var atom in drawing.Atoms)
            target.AddAtom(atom.DeepClone());
        foreach (var bond in drawing.Bonds)
            target.AddBond(bond.DeepClone());
        foreach (var ring in drawing.Rings)
            target.AddRing(new Ring(ring.Id, ring.Template, ring.AtomIds));
        drawing.CopyAnnotationsTo(target, drawing.Atoms.ToDictionary(atom => atom.Id, atom => atom.Id), drawing.Bonds.ToDictionary(bond => bond.Id, bond => bond.Id), drawing.Rings.ToDictionary(ring => ring.Id, ring => ring.Id), false);
    }
}
