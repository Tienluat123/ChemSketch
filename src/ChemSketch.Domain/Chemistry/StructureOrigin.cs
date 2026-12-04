namespace ChemSketch.Domain.Chemistry;

public sealed record StructureOrigin(Guid Id, int PubChemCid, string Name, string Formula,
    DateTimeOffset RetrievedAt, IReadOnlyList<Guid> AtomIds)
{
    public string Url => "https://pubchem.ncbi.nlm.nih.gov/compound/" + PubChemCid;
}
