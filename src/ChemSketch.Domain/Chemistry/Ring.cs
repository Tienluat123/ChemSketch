namespace ChemSketch.Domain.Chemistry;

public sealed class Ring
{
    public Ring(Guid id, RingTemplate template, IEnumerable<Guid> atomIds)
    {
        Id = id;
        Template = template;
        AtomIds = Array.AsReadOnly(atomIds.ToArray());
    }

    public Guid Id
    {
        get;
    }
    public RingTemplate Template
    {
        get; set;
    }
    public IReadOnlyList<Guid> AtomIds
    {
        get;
    }
}
