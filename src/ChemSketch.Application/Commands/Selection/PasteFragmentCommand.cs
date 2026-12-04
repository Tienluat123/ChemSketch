using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Domain.Documents;

namespace ChemSketch.Application.Commands.Selection;

public sealed class PasteFragmentCommand : IDocumentCommand
{
    private readonly Molecule source;
    private readonly Point2D offset;
    private readonly DiagramItem[] mechanisms;
    public IReadOnlySet<Guid> CreatedAtomIds { get; private set; } = new HashSet<Guid>();
    public PasteFragmentCommand(Molecule source, Point2D offset, IEnumerable<DiagramItem>? mechanisms = null)
    {
        this.source = source.DeepClone();
        this.offset = offset;
        this.mechanisms = mechanisms?.Select(item => item.DeepClone()).ToArray() ?? [];
    }
    public void Execute(DocumentSession session)
    {
        if (!double.IsFinite(offset.X) || !double.IsFinite(offset.Y))
            throw new ArgumentException("Invalid paste offset.");
        var target = session.GetOrCreateActiveMolecule();
        var ids = new Dictionary<Guid, Guid>();
        foreach (var atom in source.Atoms)
        {
            var copy = new Atom(Guid.NewGuid(), atom.Element, MolecularGraph.Translate(atom.Position, offset), atom.Charge, atom.ShowCarbonLabel, atom.Notation);
            target.AddAtom(copy);
            ids.Add(atom.Id, copy.Id);
        }
        var bondIds = source.Bonds.ToDictionary(bond => bond.Id, _ => Guid.NewGuid());
        var ringIds = source.Rings.ToDictionary(ring => ring.Id, _ => Guid.NewGuid());
        foreach (var bond in source.Bonds)
            target.AddBond(new Bond(bondIds[bond.Id], ids[bond.StartAtomId], ids[bond.EndAtomId], bond.Order, bond.Style, bond.StereoReversed, bond.Kind, bond.DirectionReversed, bond.StereoLabel));
        foreach (var ring in source.Rings)
            target.AddRing(new Ring(ringIds[ring.Id], ring.Template, ring.AtomIds.Select(id => ids[id])));
        source.CopyAnnotationsTo(target, ids, bondIds, ringIds, true);
        foreach (var item in mechanisms)
        {
            DiagramAnchor? Remap(DiagramAnchor? anchor) => anchor is null ? null : anchor with
            {
                TargetId = anchor.Kind == DiagramAnchorKind.Atom ? ids[anchor.TargetId] : bondIds[anchor.TargetId],
                ReferenceBondId = anchor.ReferenceBondId is Guid reference ? bondIds[reference] : null
            };
            session.Document.AddDiagramItem(new DiagramItem(Guid.NewGuid(), item.Kind,
                MolecularGraph.Translate(item.Start, offset), MolecularGraph.Translate(item.End, offset),
                item.Text, item.AboveText, item.BelowText)
            {
                Bend = item.Bend, StartAnchor = Remap(item.StartAnchor), EndAnchor = Remap(item.EndAnchor)
            });
        }
        CreatedAtomIds = ids.Values.ToHashSet();
    }
}
