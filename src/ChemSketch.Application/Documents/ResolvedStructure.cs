using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Documents;

public sealed record ResolvedStructure(int Cid, string Name, string Formula, Molecule Molecule)
{
    public string SourceUrl => "https://pubchem.ncbi.nlm.nih.gov/compound/" + Cid;
}
