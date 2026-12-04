using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Bonds;

public sealed class ChangeBondStyleCommand(Guid bondId, BondStyle style, bool reverse = false) : IDocumentCommand
{
    public void Execute(DocumentSession session)
    {
        if (!Enum.IsDefined(style))
            throw new ArgumentException("Invalid bond style.");
        var bond = session.Document.Molecules.SelectMany(molecule => molecule.Bonds).FirstOrDefault(bond => bond.Id == bondId)
            ?? throw new InvalidOperationException("The bond does not exist.");
        bond.Style = style;
        if (style != BondStyle.Plain)
        {
            bond.Order = BondOrder.Single;
            bond.Kind = BondKind.Covalent;
        }
        bond.StereoReversed = style != BondStyle.Plain && reverse;
    }
}
