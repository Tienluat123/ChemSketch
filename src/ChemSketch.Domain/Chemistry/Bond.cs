namespace ChemSketch.Domain.Chemistry;

public sealed class Bond
{
    public Bond(Guid id, Guid startAtomId, Guid endAtomId, BondOrder order)
    {
        Id = id;
        StartAtomId = startAtomId;
        EndAtomId = endAtomId;
        Order = order;
    }

    public Guid Id { get; }
    public Guid StartAtomId { get; }
    public Guid EndAtomId { get; }
    public BondOrder Order { get; set; }
}
