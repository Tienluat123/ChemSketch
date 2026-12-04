namespace ChemSketch.Domain.Chemistry;

public sealed class Bond
{
    public Bond(Guid id, Guid startAtomId, Guid endAtomId, BondOrder order,
        BondStyle style = BondStyle.Plain, bool stereoReversed = false, BondKind kind = BondKind.Covalent, bool directionReversed = false, string stereoLabel = "")
    {
        Id = id;
        StartAtomId = startAtomId;
        EndAtomId = endAtomId;
        Order = order;
        Style = style;
        StereoReversed = stereoReversed;
        Kind = kind;
        DirectionReversed = directionReversed;
        StereoLabel = stereoLabel;
    }

    public Guid Id
    {
        get;
    }
    public Guid StartAtomId
    {
        get;
    }
    public Guid EndAtomId
    {
        get;
    }
    public BondOrder Order
    {
        get; set;
    }
    public BondStyle Style
    {
        get; set;
    }
    public bool StereoReversed
    {
        get; set;
    }
    public BondKind Kind
    {
        get; set;
    }
    public bool DirectionReversed
    {
        get; set;
    }
    public string StereoLabel
    {
        get; set;
    }
    public bool IsStructural => Kind is BondKind.Covalent or BondKind.Coordinate;
    public Bond DeepClone() => new(Id, StartAtomId, EndAtomId, Order, Style, StereoReversed, Kind, DirectionReversed, StereoLabel);

}
