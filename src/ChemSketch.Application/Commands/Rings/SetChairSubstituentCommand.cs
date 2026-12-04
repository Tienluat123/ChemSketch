using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Rings;

public sealed class SetChairSubstituentCommand(RingSubstituent item) : IDocumentCommand
{
    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules.FirstOrDefault(candidate => candidate.Rings.Any(ring => ring.Id == item.RingId))
            ?? throw new InvalidOperationException("The chair no longer exists.");
        var ring = molecule.Rings.First(ring => ring.Id == item.RingId);
        if (!ChairGeometry.IsChair(ring.Template))
            throw new ArgumentException("Choose a chair ring.");
        if (molecule.Substituents.Any(existing => existing.RingId == item.RingId && existing.AnchorAtomId == item.AnchorAtomId && existing.Face == item.Face && existing.BondId != item.BondId))
            throw new ArgumentException("This atom already has a substituent on the selected face.");
        var frame = RingFrame.Fit(ChairGeometry.Vertices(ring.Template == RingTemplate.ChairFlipped), ring.AtomIds.Select(id => molecule.Atoms.First(atom => atom.Id == id).Position).ToArray());
        molecule.SetSubstituent(item);
        ChairSubstituentLayout.Place(molecule, ring, item, frame);
    }
}
