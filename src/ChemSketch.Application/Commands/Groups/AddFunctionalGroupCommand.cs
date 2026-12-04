using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Groups;

public sealed class AddFunctionalGroupCommand : IDocumentCommand
{
    private readonly FunctionalGroupKind kind;
    private readonly Point2D position;
    private readonly Guid? parentId;
    public Guid AnchorId
    {
        get; private set;
    }
    public AddFunctionalGroupCommand(FunctionalGroupKind kind, Point2D position, Guid? parentId = null)
    {
        this.kind = kind;
        this.position = position;
        this.parentId = parentId;
    }
    public void Execute(DocumentSession session)
    {
        if (!Enum.IsDefined(kind) || !double.IsFinite(position.X) || !double.IsFinite(position.Y))
            throw new ArgumentException("Invalid functional group.");
        var molecule = parentId.HasValue ? session.Document.Molecules.FirstOrDefault(candidate => candidate.ContainsAtom(parentId.Value))
            ?? throw new InvalidOperationException("The attachment atom no longer exists.") : session.GetOrCreateActiveMolecule();
        var parent = parentId is Guid id ? molecule.Atoms.First(atom => atom.Id == id) : null;
        var rotation = parent is null ? 0 : Math.Atan2(position.Y - parent.Position.Y, position.X - parent.Position.X);
        var drawing = FunctionalGroupFactory.Create(kind, position, rotation);
        var group = drawing.Groups.Single();
        foreach (var atom in drawing.Atoms)
            molecule.AddAtom(atom.DeepClone());
        foreach (var bond in drawing.Bonds)
            molecule.AddBond(bond.DeepClone());
        foreach (var ring in drawing.Rings)
            molecule.AddRing(new Ring(ring.Id, ring.Template, ring.AtomIds));
        molecule.SetGroup(group);
        AnchorId = group.AnchorAtomId;
        if (parent is not null)
            molecule.AddBond(parent.Id, AnchorId);
    }
}
