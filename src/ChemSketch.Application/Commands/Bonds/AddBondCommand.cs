using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Bonds;

public sealed class AddBondCommand : IDocumentCommand
{
    private readonly Guid startAtomId;
    private readonly Guid endAtomId;
    private readonly BondOrder order;

    public AddBondCommand(
        Guid startAtomId,
        Guid endAtomId,
        BondOrder order = BondOrder.Single)
    {
        this.startAtomId = startAtomId;
        this.endAtomId = endAtomId;
        this.order = order;
    }

    public Bond? CreatedBond
    {
        get; private set;
    }

    public void Execute(DocumentSession session)
    {
        var molecule = session.Document.Molecules.FirstOrDefault(molecule => molecule.ContainsAtom(startAtomId))
            ?? throw new InvalidOperationException("The first atom does not belong to the document.");
        CreatedBond = molecule.AddBond(startAtomId, endAtomId, order);
    }
}
