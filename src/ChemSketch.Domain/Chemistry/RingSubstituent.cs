namespace ChemSketch.Domain.Chemistry;

public enum RingFace
{
    Up, Down
}
public sealed record RingSubstituent(Guid BondId, Guid RingId, Guid AnchorAtomId, RingFace Face);
