namespace ChemSketch.Domain.Chemistry;

public sealed record ChemicalGroup(Guid Id, string Alias, Guid AnchorAtomId, IReadOnlyList<Guid> AtomIds, bool Collapsed = true);
