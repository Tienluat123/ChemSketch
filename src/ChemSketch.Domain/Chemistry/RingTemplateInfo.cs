namespace ChemSketch.Domain.Chemistry;

public sealed record RingTemplateInfo(RingTemplate Template, string Name, int? Size, string Description,
    int AdditionalAtoms = 0)
{
    public int? AtomCount => Size + AdditionalAtoms;
}
