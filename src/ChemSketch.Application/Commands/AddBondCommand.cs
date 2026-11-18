using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands;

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

    public Bond? CreatedBond { get; private set; }

    public void Execute(DocumentSession session)
    {
        var molecule = session.GetOrCreateActiveMolecule();
        CreatedBond = molecule.AddBond(startAtomId, endAtomId, order);
    }
}
