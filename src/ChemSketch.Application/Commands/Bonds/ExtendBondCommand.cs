using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Bonds;

public sealed class ExtendBondCommand(Guid? startAtomId, Guid? endAtomId, Point2D start, Point2D end,
    BondOrder order, BondStyle style, BondKind kind = BondKind.Covalent) : IDocumentCommand
{
    public Bond? CreatedBond
    {
        get; private set;
    }
    public void Execute(DocumentSession session)
    {
        if (!double.IsFinite(start.X) || !double.IsFinite(start.Y) || !double.IsFinite(end.X) || !double.IsFinite(end.Y))
            throw new ArgumentException("Invalid bond coordinates.");
        if (!Enum.IsDefined(order) || !Enum.IsDefined(style) || !Enum.IsDefined(kind))
            throw new ArgumentException("Invalid bond type.");
        if ((!startAtomId.HasValue || !endAtomId.HasValue) && Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2) < .001)
            throw new ArgumentException("A bond must have distinct endpoints.");
        var firstOwner = session.Document.Molecules.FirstOrDefault(molecule => startAtomId is Guid first && molecule.ContainsAtom(first));
        var secondOwner = session.Document.Molecules.FirstOrDefault(molecule => endAtomId is Guid second && molecule.ContainsAtom(second));
        if (startAtomId.HasValue && firstOwner is null || endAtomId.HasValue && secondOwner is null)
            throw new InvalidOperationException("A bond endpoint no longer exists.");
        if (firstOwner is not null && secondOwner is not null && firstOwner != secondOwner)
            throw new InvalidOperationException("These atoms belong to different molecules.");
        var molecule = firstOwner ?? secondOwner ?? session.GetOrCreateActiveMolecule();
        var firstId = startAtomId ?? molecule.AddAtom(Element.Carbon, start).Id;
        var secondId = endAtomId ?? molecule.AddAtom(Element.Carbon, end).Id;
        CreatedBond = molecule.AddBond(firstId, secondId, style == BondStyle.Plain ? order : BondOrder.Single);
        CreatedBond.Style = kind == BondKind.Covalent ? style : BondStyle.Plain;
        CreatedBond.Kind = kind;
        if (kind != BondKind.Covalent)
            CreatedBond.Order = BondOrder.Single;
    }
}
