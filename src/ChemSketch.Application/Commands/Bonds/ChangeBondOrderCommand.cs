using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Bonds;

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
        if (order is not (BondOrder.Single or BondOrder.Double or BondOrder.Triple or BondOrder.Aromatic))
        {
            throw new ArgumentOutOfRangeException(nameof(order), "Choose Single, Double, Triple, or Aromatic.");
        }

        var bond = session.Document.Molecules
            .SelectMany(molecule => molecule.Bonds)
            .FirstOrDefault(candidate => candidate.Id == bondId);
        if (bond is null)
        {
            throw new InvalidOperationException("The bond does not belong to the document.");
        }

        bond.Order = order;
        if (order != BondOrder.Single)
        {
            bond.Kind = BondKind.Covalent;
            bond.Style = BondStyle.Plain;
            bond.StereoReversed = false;
        }
    }
}
