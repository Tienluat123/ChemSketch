using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Rings;

public sealed class FlipChairCommand(Guid ringId) : IDocumentCommand
{
    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules.FirstOrDefault(candidate => candidate.Rings.Any(ring => ring.Id == ringId))
            ?? throw new InvalidOperationException("The chair no longer exists.");
        var ring = molecule.Rings.First(ring => ring.Id == ringId);
        if (!ChairGeometry.IsChair(ring.Template))
            throw new ArgumentException("Choose a chair ring.");
        if (molecule.Rings.Any(other => other.Id != ring.Id && other.AtomIds.Intersect(ring.AtomIds).Any()))
            throw new ArgumentException("Flip is available for a chair without a fused or spiro ring.");
        var members = ring.AtomIds.ToHashSet();
        var external = molecule.Bonds.Where(bond => bond.IsStructural && members.Contains(bond.StartAtomId) != members.Contains(bond.EndAtomId)).ToArray();
        foreach (var bond in external)
            if (!molecule.Substituents.Any(item => item.RingId == ringId && item.BondId == bond.Id))
                throw new ArgumentException("Set Up/Down for each external substituent before flipping the chair.");
        var frame = RingFrame.Fit(ChairGeometry.Vertices(ring.Template == RingTemplate.ChairFlipped), ring.AtomIds.Select(id => molecule.Atoms.First(atom => atom.Id == id).Position).ToArray());
        ring.Template = ring.Template == RingTemplate.Chair ? RingTemplate.ChairFlipped : RingTemplate.Chair;
        var next = ChairGeometry.Vertices(ring.Template == RingTemplate.ChairFlipped);
        for (var index = 0; index < ring.AtomIds.Count; index++)
            molecule.Atoms.First(atom => atom.Id == ring.AtomIds[index]).Position = frame.Apply(next[index]);
        foreach (var item in molecule.Substituents.Where(item => item.RingId == ringId))
            ChairSubstituentLayout.Place(molecule, ring, item, frame);
    }
}
