using ChemSketch.Domain.Geometry;

namespace ChemSketch.Domain.Documents;

public enum DiagramAnchorKind
{
    Atom,
    Bond
}

// Offset follows a local bond frame, so a lone-pair attachment rotates with its Atom.
public sealed record DiagramAnchor(DiagramAnchorKind Kind, Guid TargetId, Point2D Offset, double Fraction = .5, Guid? ReferenceBondId = null)
{
    public void Validate()
    {
        if (!Enum.IsDefined(Kind) || TargetId == Guid.Empty || ReferenceBondId == Guid.Empty
            || !double.IsFinite(Offset.X) || !double.IsFinite(Offset.Y)
            || !double.IsFinite(Fraction) || Fraction < 0 || Fraction > 1
            || Kind == DiagramAnchorKind.Bond && ReferenceBondId is not null)
            throw new ArgumentException("Điểm bám mũi tên không hợp lệ.");
    }
}
