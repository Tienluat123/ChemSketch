using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands;

public sealed class ChangeBondOrderCommand : IDocumentCommand
{
    private readonly Guid bondId;
    private readonly BondOrder order;

    public ChangeBondOrderCommand(Guid bondId, BondOrder order)
    {
        this.bondId = bondId;
        this.order = order;
    }

    public void Execute(DocumentSession session)
    {
        if (order is not (BondOrder.Single or BondOrder.Double or BondOrder.Triple))
        {
            throw new ArgumentOutOfRangeException(nameof(order), "Choose Single, Double, or Triple.");
        }

        var bond = session.Document.Molecules
            .SelectMany(molecule => molecule.Bonds)
            .FirstOrDefault(candidate => candidate.Id == bondId);
        if (bond is null)
        {
            throw new InvalidOperationException("The bond does not belong to the document.");
        }

        bond.Order = order;
    }
}
