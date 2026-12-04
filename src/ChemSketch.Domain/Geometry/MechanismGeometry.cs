using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;

namespace ChemSketch.Domain.Geometry;

public static class MechanismGeometry
{
    public static QuadraticCurve Curve(DiagramItem item)
    {
        var dx = item.End.X - item.Start.X;
        var dy = item.End.Y - item.Start.Y;
        var control = new Point2D((item.Start.X + item.End.X) / 2 - 2 * dy * item.Bend,
            (item.Start.Y + item.End.Y) / 2 + 2 * dx * item.Bend);
        return new(item.Start, control, item.End);
    }

    // The dragged midpoint is Q(0.5), rather than the Bézier control point.
    public static double BendThrough(DiagramItem item, Point2D midpoint)
    {
        var dx = item.End.X - item.Start.X;
        var dy = item.End.Y - item.Start.Y;
        var squared = dx * dx + dy * dy;
        if (squared < 1e-9)
            return item.Bend;
        var middleX = (item.Start.X + item.End.X) / 2;
        var middleY = (item.Start.Y + item.End.Y) / 2;
        return Math.Clamp((-(midpoint.X - middleX) * dy + (midpoint.Y - middleY) * dx) / squared, -2, 2);
    }

    public static DiagramItem Resolve(ChemicalDocument? document, DiagramItem item, Func<Atom, Point2D>? position = null)
    {
        var result = item.DeepClone();
        if (document is null || !item.IsElectronFlow)
            return result;
        result.Start = ResolveAnchor(document, item.StartAnchor, position) ?? item.Start;
        result.End = ResolveAnchor(document, item.EndAnchor, position) ?? item.End;
        return result;
    }

    public static Point2D? ResolveAnchor(ChemicalDocument document, DiagramAnchor? anchor, Func<Atom, Point2D>? position = null)
    {
        if (anchor is null)
            return null;
        position ??= atom => atom.Position;
        foreach (var molecule in document.Molecules)
        {
            Point2D origin;
            var unit = new Point2D(1, 0);
            if (anchor.Kind == DiagramAnchorKind.Atom)
            {
                var atom = molecule.Atoms.FirstOrDefault(atom => atom.Id == anchor.TargetId);
                if (atom is null)
                    continue;
                origin = position(atom);
                if (anchor.ReferenceBondId is Guid reference)
                {
                    var bond = molecule.Bonds.FirstOrDefault(bond => bond.Id == reference && bond.IsStructural
                        && (bond.StartAtomId == atom.Id || bond.EndAtomId == atom.Id));
                    if (bond is null)
                        return null;
                    var other = molecule.Atoms.First(atom => atom.Id == (bond.StartAtomId == anchor.TargetId ? bond.EndAtomId : bond.StartAtomId));
                    unit = Unit(origin, position(other));
                }
            }
            else
            {
                var bond = molecule.Bonds.FirstOrDefault(bond => bond.Id == anchor.TargetId);
                if (bond is null)
                    continue;
                var start = position(molecule.Atoms.First(atom => atom.Id == bond.StartAtomId));
                var end = position(molecule.Atoms.First(atom => atom.Id == bond.EndAtomId));
                origin = new(start.X + (end.X - start.X) * anchor.Fraction, start.Y + (end.Y - start.Y) * anchor.Fraction);
                unit = Unit(start, end);
            }

            return new(origin.X + unit.X * anchor.Offset.X - unit.Y * anchor.Offset.Y, origin.Y + unit.Y * anchor.Offset.X + unit.X * anchor.Offset.Y);
        }

        return null;
    }

    public static Point2D Unit(Point2D start, Point2D end)
    {
        var length = Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2));
        return length < 1e-9 ? new(1, 0) : new((end.X - start.X) / length, (end.Y - start.Y) / length);
    }
}
