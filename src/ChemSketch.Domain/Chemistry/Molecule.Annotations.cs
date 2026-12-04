namespace ChemSketch.Domain.Chemistry;

public sealed partial class Molecule
{
    private readonly List<StructureOrigin> origins = new();
    public IReadOnlyList<StructureOrigin> Origins => origins;
    public void AddOrigin(StructureOrigin origin)
    {
        ValidateMembers(origin.AtomIds);
        if (origin.Id == Guid.Empty || origin.PubChemCid <= 0 || string.IsNullOrWhiteSpace(origin.Name)
            || string.IsNullOrWhiteSpace(origin.Formula) || origin.Name.Length > 2000 || origin.Formula.Length > 500
            || origins.Any(existing => existing.Id == origin.Id))
            throw new ArgumentException("Invalid structure origin.");
        origins.Add(origin with { AtomIds = Array.AsReadOnly(origin.AtomIds.ToArray()) });
    }
    private readonly List<ChemicalGroup> groups = new();
    private readonly List<ChemicalBracket> brackets = new();
    private readonly List<DrawingProjection> projections = new();
    private readonly List<RingSubstituent> substituents = new();
    public IReadOnlyList<ChemicalGroup> Groups => groups;
    public IReadOnlyList<ChemicalBracket> Brackets => brackets;
    public IReadOnlyList<DrawingProjection> Projections => projections;
    public IReadOnlyList<RingSubstituent> Substituents => substituents;

    public void SetGroup(ChemicalGroup group)
    {
        ValidateMembers(group.AtomIds);
        if (!group.AtomIds.Contains(group.AnchorAtomId) || string.IsNullOrWhiteSpace(group.Alias) || group.Alias.Length > 24
            || groups.Any(existing => existing.Id != group.Id && existing.AtomIds.Intersect(group.AtomIds).Any()))
            throw new ArgumentException("Invalid or overlapping chemical group.");
        if (group.Collapsed && bonds.Any(bond => bond.IsStructural
            && group.AtomIds.Contains(bond.StartAtomId) != group.AtomIds.Contains(bond.EndAtomId)
            && (group.AtomIds.Contains(bond.StartAtomId) ? bond.StartAtomId : bond.EndAtomId) != group.AnchorAtomId))
            throw new ArgumentException("This group has another external connection; expand it before editing.");
        group = group with
        {
            AtomIds = Array.AsReadOnly(group.AtomIds.ToArray())
        };
        groups.RemoveAll(existing => existing.Id == group.Id);
        groups.Add(group);
    }

    public void SetBracket(ChemicalBracket bracket)
    {
        ValidateMembers(bracket.AtomIds);
        if (!Enum.IsDefined(bracket.Kind) || bracket.RepeatLabel is null || bracket.RepeatLabel.Length > 32 || bracket.RepeatLabel.Any(char.IsControl))
            throw new ArgumentException("Invalid bracket label.");
        bracket = bracket with
        {
            AtomIds = Array.AsReadOnly(bracket.AtomIds.ToArray())
        };
        brackets.RemoveAll(existing => existing.Id == bracket.Id);
        brackets.Add(bracket);
    }
    public void RemoveBracket(Guid id) => brackets.RemoveAll(bracket => bracket.Id == id);

    public void AddProjection(DrawingProjection projection)
    {
        ValidateMembers(projection.AtomIds);
        if (!Enum.IsDefined(projection.Kind) || projection.AtomIds.Count < projection.CoreCount || projections.Any(existing => existing.Id == projection.Id))
            throw new ArgumentException("Invalid projection data.");
        projections.Add(projection with
        {
            AtomIds = Array.AsReadOnly(projection.AtomIds.ToArray())
        });
    }

    public void SetSubstituent(RingSubstituent substituent)
    {
        var ring = rings.FirstOrDefault(candidate => candidate.Id == substituent.RingId);
        var bond = bonds.FirstOrDefault(candidate => candidate.Id == substituent.BondId);
        if (!Enum.IsDefined(substituent.Face) || ring is null || !Geometry.ChairGeometry.IsChair(ring.Template) || bond is null || !ring.AtomIds.Contains(substituent.AnchorAtomId)
            || ring.AtomIds.Contains(bond.StartAtomId) && ring.AtomIds.Contains(bond.EndAtomId)
            || bond.StartAtomId != substituent.AnchorAtomId && bond.EndAtomId != substituent.AnchorAtomId)
            throw new ArgumentException("Invalid chair substituent.");
        substituents.RemoveAll(existing => existing.BondId == substituent.BondId);
        substituents.Add(substituent);
    }

    public void ForgetGroupsContaining(Guid atomId) => groups.RemoveAll(group => group.AtomIds.Contains(atomId));

    public bool IsAtomVisible(Guid atomId) => !groups.Any(group => group.Collapsed && group.AnchorAtomId != atomId && group.AtomIds.Contains(atomId));
    public ChemicalGroup? CollapsedGroup(Guid atomId) => groups.FirstOrDefault(group => group.Collapsed && group.AnchorAtomId == atomId);
    public DrawingProjection? NewmanAxis(Bond bond) => projections.FirstOrDefault(projection => projection.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered
        && (projection.AtomIds[0] == bond.StartAtomId && projection.AtomIds[1] == bond.EndAtomId || projection.AtomIds[0] == bond.EndAtomId && projection.AtomIds[1] == bond.StartAtomId));

    public IReadOnlyList<Guid> CoupledAtoms(Guid atomId)
    {
        var group = groups.FirstOrDefault(candidate => candidate.Collapsed && candidate.AtomIds.Contains(atomId));
        if (group is not null)
            return group.AtomIds;
        var projection = projections.FirstOrDefault(candidate => candidate.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered && candidate.AtomIds.Take(2).Contains(atomId));
        return projection is not null ? projection.AtomIds.Take(2).ToArray() : [atomId];
    }

    private void ValidateMembers(IReadOnlyList<Guid>? ids)
    {
        if (ids is null || ids.Count == 0 || ids.Distinct().Count() != ids.Count || ids.Any(id => !ContainsAtom(id)))
            throw new ArgumentException("Annotation atoms must exist and have distinct IDs.");
    }

    private void CleanAnnotations(Guid? removedAtom = null)
    {
        origins.RemoveAll(origin => origin.AtomIds.Any(id => !ContainsAtom(id)));
        groups.RemoveAll(group => group.AtomIds.Any(id => !ContainsAtom(id)));
        brackets.RemoveAll(bracket => bracket.AtomIds.Any(id => !ContainsAtom(id)));
        foreach (var projection in projections.ToArray())
        {
            if (projection.AtomIds.Take(projection.CoreCount).Any(id => !ContainsAtom(id)))
            {
                projections.Remove(projection);
                continue;
            }
            if (removedAtom is Guid id && projection.AtomIds.Contains(id))
            {
                projections.Remove(projection);
                projections.Add(projection with
                {
                    AtomIds = projection.AtomIds.Where(candidate => candidate != id).ToArray()
                });
            }
        }
        substituents.RemoveAll(item => !ContainsBond(item.BondId) || !rings.Any(ring => ring.Id == item.RingId));
    }

    public void CopyAnnotationsTo(Molecule target, IReadOnlyDictionary<Guid, Guid> atomIds,
        IReadOnlyDictionary<Guid, Guid> bondIds, IReadOnlyDictionary<Guid, Guid> ringIds, bool newIds)
    {
        foreach (var origin in origins.Where(origin => origin.AtomIds.All(atomIds.ContainsKey)))
            target.AddOrigin(origin with
            {
                Id = newIds ? Guid.NewGuid() : origin.Id,
                AtomIds = origin.AtomIds.Select(id => atomIds[id]).ToArray()
            });
        foreach (var group in groups.Where(group => group.AtomIds.All(atomIds.ContainsKey)))
            target.SetGroup(group with
            {
                Id = newIds ? Guid.NewGuid() : group.Id,
                AnchorAtomId = atomIds[group.AnchorAtomId],
                AtomIds = group.AtomIds.Select(id => atomIds[id]).ToArray()
            });
        foreach (var bracket in brackets.Where(bracket => bracket.AtomIds.All(atomIds.ContainsKey)))
            target.SetBracket(bracket with
            {
                Id = newIds ? Guid.NewGuid() : bracket.Id,
                AtomIds = bracket.AtomIds.Select(id => atomIds[id]).ToArray()
            });
        foreach (var projection in projections.Where(projection => projection.AtomIds.All(atomIds.ContainsKey)))
            target.AddProjection(projection with
            {
                Id = newIds ? Guid.NewGuid() : projection.Id,
                AtomIds = projection.AtomIds.Select(id => atomIds[id]).ToArray()
            });
        foreach (var item in substituents.Where(item => bondIds.ContainsKey(item.BondId) && ringIds.ContainsKey(item.RingId)))
            target.SetSubstituent(item with
            {
                BondId = bondIds[item.BondId],
                RingId = ringIds[item.RingId],
                AnchorAtomId = atomIds[item.AnchorAtomId]
            });
    }
}
