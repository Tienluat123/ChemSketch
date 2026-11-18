using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Domain.Documents;

public sealed class ChemicalDocument
{
    private readonly List<Molecule> molecules = new();

    public ChemicalDocument(Guid id, string title)
    {
        Id = id;
        Title = title;
    }

    public Guid Id { get; }
    public string Title { get; set; }
    public IReadOnlyList<Molecule> Molecules => molecules;

    public void AddMolecule(Molecule molecule)
    {
        ArgumentNullException.ThrowIfNull(molecule);
        molecules.Add(molecule);
    }

    public ChemicalDocument DeepClone()
    {
        var clone = new ChemicalDocument(Id, Title);
        foreach (var molecule in molecules)
        {
            clone.AddMolecule(molecule.DeepClone());
        }

        return clone;
    }
}
