using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Application.Commands.Bonds;

public sealed class SetBondNotationCommand : IDocumentCommand
{
    private readonly Guid bondId;
    private readonly BondKind kind;
    private readonly string label;
    private readonly bool reversed;
    public SetBondNotationCommand(Guid bondId, BondKind kind, string label, bool reversed)
    {
        this.bondId = bondId;
        this.kind = kind;
        this.label = label;
        this.reversed = reversed;
    }
    public void Execute(DocumentSession session)
    {
        if (!Enum.IsDefined(kind) || label is not ("" or "E" or "Z" or "cis" or "trans"))
            throw new ArgumentException("Invalid bond kind or stereo label.");
        var bond = session.Document.Molecules.SelectMany(molecule => molecule.Bonds).FirstOrDefault(candidate => candidate.Id == bondId)
            ?? throw new InvalidOperationException("The bond no longer exists.");
        bond.Kind = kind;
        bond.StereoLabel = label;
        bond.DirectionReversed = reversed;
        if (kind != BondKind.Covalent)
        {
            bond.Order = BondOrder.Single;
            bond.Style = BondStyle.Plain;
            bond.StereoReversed = false;
        }
    }
}
