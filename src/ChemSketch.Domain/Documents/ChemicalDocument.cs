using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Domain.Documents;

public sealed partial class ChemicalDocument
{
    private readonly List<Molecule> molecules = new();
    private readonly List<DiagramItem> diagramItems = new();

    public ChemicalDocument(Guid id, string title)
    {
        Id = id;
        Title = title;
    }

    public Guid Id
    {
        get;
    }
    public string Title
    {
        get; set;
    }
    public IReadOnlyList<Molecule> Molecules => molecules;
    public IReadOnlyList<DiagramItem> DiagramItems => diagramItems;

    public void AddDiagramItem(DiagramItem item)
    {
        item.Validate();
        ValidateMechanismAnchors(item);
        if (diagramItems.Any(existing => existing.Id == item.Id))
            throw new ArgumentException("A diagram item with this ID already exists.");
        diagramItems.Add(item);
    }

    public void RemoveDiagramItem(Guid id)
    {
        var item = diagramItems.FirstOrDefault(item => item.Id == id)
            ?? throw new InvalidOperationException("The diagram item does not exist.");
        diagramItems.Remove(item);
    }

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

        foreach (var item in diagramItems)
            clone.AddDiagramItem(item.DeepClone());

        return clone;
    }
}
