using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Domain.Geometry;

public static class ProjectionFactory
{
    public static Molecule Create(ProjectionKind kind, Point2D center, double rotation = 0)
    {
        if (!Enum.IsDefined(kind) || !double.IsFinite(center.X) || !double.IsFinite(center.Y) || !double.IsFinite(rotation))
            throw new ArgumentException("Invalid projection.");
        var molecule = new Molecule();
        var atoms = new List<Atom>();
        Atom Add(double x, double y, string? query = null, Element? element = null)
        {
            var position = new Point2D(center.X + x * Math.Cos(rotation) - y * Math.Sin(rotation), center.Y + x * Math.Sin(rotation) + y * Math.Cos(rotation));
            var atom = new Atom(Guid.NewGuid(), element ?? Element.Carbon, position, notation: query is null ? new AtomNotation() : new AtomNotation { LabelKind = AtomLabelKind.Query, QueryLabel = query });
            molecule.AddAtom(atom);
            atoms.Add(atom);
            return atom;
        }
        if (kind == ProjectionKind.Fischer)
        {
            var anchor = Add(0, 0);
            Point2D[] offsets = [new(0, -72), new(0, 72), new(-72, 0), new(72, 0)];
            for (var index = 0; index < offsets.Length; index++)
                molecule.AddBond(anchor.Id, Add(offsets[index].X, offsets[index].Y, "R" + (index + 1)).Id);
        }
        else if (kind is ProjectionKind.NewmanStaggered or ProjectionKind.NewmanEclipsed)
        {
            var front = Add(0, 0);
            var back = Add(0, 0);
            molecule.AddBond(front.Id, back.Id);
            for (var index = 0; index < 6; index++)
            {
                var angle = (-90 + index % 3 * 120 + (index >= 3 ? (kind == ProjectionKind.NewmanStaggered ? 60 : 0) : 0)) * Math.PI / 180;
                var radius = kind == ProjectionKind.NewmanEclipsed && index >= 3 ? 120 : 85;
                var tip = Add(radius * Math.Cos(angle), radius * Math.Sin(angle), "R" + (index + 1));
                molecule.AddBond(index < 3 ? front.Id : back.Id, tip.Id);
            }
        }
        else if (kind == ProjectionKind.Sawhorse)
        {
            var front = Add(-36, 28);
            var back = Add(36, -28);
            molecule.AddBond(front.Id, back.Id);
            Point2D[] tips = [new(-106, -15), new(-106, 75), new(-12, 105), new(12, -105), new(106, -75), new(106, 15)];
            for (var index = 0; index < tips.Length; index++)
                molecule.AddBond(index < 3 ? front.Id : back.Id, Add(tips[index].X, tips[index].Y, "R" + (index + 1)).Id);
        }
        else
        {
            Point2D[] points = kind == ProjectionKind.Haworth5
                ? [new(64, 0), new(20, -38), new(-52, -22), new(-52, 26), new(20, 42)]
                : [new(72, 0), new(36, -32), new(-36, -32), new(-72, 0), new(-36, 32), new(36, 32)];
            for (var index = 0; index < points.Length; index++)
                Add(points[index].X, points[index].Y, element: index == 1 ? Element.Oxygen : Element.Carbon);
            for (var index = 0; index < atoms.Count; index++)
            {
                var bond = molecule.AddBond(atoms[index].Id, atoms[(index + 1) % atoms.Count].Id);
                if (index >= atoms.Count - 2)
                    bond.Style = BondStyle.Bold;
            }
            molecule.AddRing(new Ring(Guid.NewGuid(), RingTemplate.Polygon, atoms.Select(atom => atom.Id)));
        }
        molecule.AddProjection(new DrawingProjection(Guid.NewGuid(), kind, atoms.Select(atom => atom.Id).ToArray()));
        return molecule;
    }
}
