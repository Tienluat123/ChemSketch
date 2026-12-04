using ChemSketch.Domain.Geometry;

namespace ChemSketch.Domain.Documents;

public sealed partial class ChemicalDocument
{
    public void ValidateMechanismAnchors(DiagramItem item)
    {
        foreach (var anchor in new[]
        {
            item.StartAnchor,
            item.EndAnchor
        }

        )
            if (anchor is not null && MechanismGeometry.ResolveAnchor(this, anchor)is null)
                throw new ArgumentException("Atom/Bond mà mũi tên bám vào không còn tồn tại.");
    }

    // Run inside the same command transaction, so deletion and attachment cleanup undo together.
    public void SynchronizeMechanisms()
    {
        foreach (var item in diagramItems.Where(item => item.IsElectronFlow).ToArray())
        {
            if (new[]
            {
                item.StartAnchor,
                item.EndAnchor
            }.Any(anchor => anchor is not null && MechanismGeometry.ResolveAnchor(this, anchor)is null))
            {
                diagramItems.Remove(item);
                continue;
            }

            var resolved = MechanismGeometry.Resolve(this, item);
            item.Start = resolved.Start;
            item.End = resolved.End;
        }
    }

    public IEnumerable<DiagramItem> AttachedMechanisms(IReadOnlySet<Guid> atomIds)
    {
        bool Included(DiagramAnchor? anchor)
        {
            if (anchor is null)
                return true;
            bool BondIncluded(Guid id) => Molecules.SelectMany(molecule => molecule.Bonds).Any(bond => bond.Id == id && atomIds.Contains(bond.StartAtomId) && atomIds.Contains(bond.EndAtomId));
            return anchor.Kind == DiagramAnchorKind.Bond ? BondIncluded(anchor.TargetId) : atomIds.Contains(anchor.TargetId) && (anchor.ReferenceBondId is not Guid reference || BondIncluded(reference));
        }

        return DiagramItems.Where(item => item.IsElectronFlow && (item.StartAnchor is not null || item.EndAnchor is not null) && Included(item.StartAnchor) && Included(item.EndAnchor));
    }
}
