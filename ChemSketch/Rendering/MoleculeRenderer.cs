using ChemSketch.Rendering.Atoms;
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Rendering;

public sealed class MoleculeRenderer
{
    private const double AtomLabelInset = 18;
    private readonly AtomLabelRenderer labelRenderer;
    private readonly Bonds.BondRenderer bondRenderer;
    private readonly Groups.BracketRenderer bracketRenderer;
    public MoleculeRenderer(IBrush? paper = null)
    {
        labelRenderer = new(paper);
        bondRenderer = new(paper);
        bracketRenderer = new(paper);
    }
    private const double CarbonMarkerRadius = 3;
    private const double HighlightRadius = 24;
    private readonly Pen bondPen = new(new SolidColorBrush(Color.Parse("#27343E")), 3);
    private readonly Pen selectedAtomPen = new(new SolidColorBrush(Color.Parse("#4C9AFF")), 2);
    private readonly Pen pendingBondPen = new(new SolidColorBrush(Color.Parse("#E1A74D")), 2);
    private readonly Pen hoverPen = new(new SolidColorBrush(Color.Parse("#38A3D1")), 1.5);
    private readonly IBrush defaultAtomBrush = new SolidColorBrush(Color.Parse("#344653"));

    public void Render(
        DrawingContext context,
        ChemicalDocument document,
        Func<Atom, Point2D> getPosition,
        Guid? selectedAtomId,
        Guid? selectedBondId,
        Guid? pendingBondStartAtomId,
        Guid? hoveredAtomId = null,
        Guid? hoveredBondId = null,
        IReadOnlySet<Guid>? selectedAtomIds = null)
    {
        foreach (var molecule in document.Molecules)
        {
            var atomsById = molecule.Atoms.ToDictionary(atom => atom.Id);
            var positionsById = molecule.Atoms.ToDictionary(atom => atom.Id, getPosition);
            var connectedAtomIds = new HashSet<Guid>();
            var hidden = molecule.Atoms.Where(atom => !molecule.IsAtomVisible(atom.Id)).Select(atom => atom.Id).ToHashSet();
            foreach (var bond in molecule.Bonds.OrderBy(bond => bond.Style == BondStyle.Bold ? 1 : 0))
            {
                if (hidden.Contains(bond.StartAtomId) || hidden.Contains(bond.EndAtomId) || molecule.NewmanAxis(bond) is not null)
                    continue;
                if (positionsById.TryGetValue(bond.StartAtomId, out var start)
                    && positionsById.TryGetValue(bond.EndAtomId, out var end))
                {
                    connectedAtomIds.Add(bond.StartAtomId);
                    connectedAtomIds.Add(bond.EndAtomId);
                    var ring = molecule.Rings.FirstOrDefault(ring => HasEdge(ring, bond));
                    Point2D? ringCenter = ring is null ? null : new Point2D(
                        ring.AtomIds.Average(id => positionsById[id].X), ring.AtomIds.Average(id => positionsById[id].Y));
                    var circle = molecule.Rings.Any(candidate => HasEdge(candidate, bond) && IsCircleRing(molecule, candidate));
                    bondRenderer.Draw(context, start, end, bond.Order, bond.Id == selectedBondId || bond.Id == hoveredBondId,
                        Math.Max(NewmanInset(molecule, bond.StartAtomId), labelRenderer.Inset(atomsById[bond.StartAtomId], molecule, start, end, molecule.CollapsedGroup(bond.StartAtomId)?.Alias)),
                        Math.Max(NewmanInset(molecule, bond.EndAtomId), labelRenderer.Inset(atomsById[bond.EndAtomId], molecule, end, start, molecule.CollapsedGroup(bond.EndAtomId)?.Alias)),
                        bond.Style, bond.StereoReversed, ringCenter, circle, bond.Kind, bond.DirectionReversed, BondLabel(molecule, bond));
                }
            }

            foreach (var ring in molecule.Rings.Where(ring => IsCircleRing(molecule, ring) && ring.AtomIds.All(id => !hidden.Contains(id))))
            {
                var vertices = ring.AtomIds.Select(id => positionsById[id]).ToArray();
                var center = new Point(vertices.Average(position => position.X), vertices.Average(position => position.Y));
                var radius = vertices.Select((position, index) => DistanceToLine(center, position, vertices[(index + 1) % vertices.Length])).Min() * .68;
                if (radius > 1)
                    context.DrawEllipse(null, bondPen, center, radius, radius);
            }

            foreach (var projection in molecule.Projections.Where(item => item.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered))
            {
                var center = positionsById[projection.AtomIds[1]];
                context.DrawEllipse(null, bondPen, new Point(center.X, center.Y), 22, 22);
            }
            foreach (var bracket in molecule.Brackets)
                bracketRenderer.Render(context, molecule, bracket, getPosition);
            foreach (var atom in molecule.Atoms.Where(atom => !hidden.Contains(atom.Id)))
            {
                DrawAtom(
                    context,
                    atom,
                    molecule,
                    positionsById[atom.Id],
                    connectedAtomIds.Contains(atom.Id),
                    atom.Id == selectedAtomId || selectedAtomIds?.Contains(atom.Id) == true,
                    atom.Id == pendingBondStartAtomId,
                    atom.Id == hoveredAtomId);
            }
        }
    }

    public void RenderRingPreview(DrawingContext context, IReadOnlyList<Point2D> positions, IReadOnlyList<Atom> sharedAtoms,
        RingTemplate template = RingTemplate.Polygon, BondOrder sharedOrder = BondOrder.Single, double opacity = .4)
    {
        var molecule = new Molecule();
        var atoms = positions.Select((position, index) => index < sharedAtoms.Count
            ? new Atom(sharedAtoms[index].Id, sharedAtoms[index].Element, position, sharedAtoms[index].Charge, sharedAtoms[index].ShowCarbonLabel, sharedAtoms[index].Notation)
            : new Atom(Guid.NewGuid(), Element.Carbon, position)).ToArray();
        foreach (var atom in atoms)
            molecule.AddAtom(atom);
        for (var index = 0; index < atoms.Length; index++)
        {
            var order = template switch
            {
                RingTemplate.Aromatic => BondOrder.Aromatic,
                RingTemplate.Benzene => (index % 2 == (sharedAtoms.Count == 2 && sharedOrder == BondOrder.Single ? 1 : 0)) ? BondOrder.Double : BondOrder.Single,
                _ => BondOrder.Single
            };
            if (index == 0 && sharedAtoms.Count == 2 && template != RingTemplate.Aromatic)
                order = sharedOrder;
            molecule.AddBond(atoms[index].Id, atoms[(index + 1) % atoms.Length].Id, order).Style
                = index == 0 && sharedAtoms.Count == 2 ? BondStyle.Plain : RingTemplateCatalog.EdgeStyle(template, index);
        }
        molecule.AddRing(new Ring(Guid.NewGuid(), template, atoms.Select(atom => atom.Id)));
        if (template == RingTemplate.Norbornane)
        {
            var bridge = molecule.AddAtom(Element.Carbon, RingTemplateGeometry.BridgePosition(positions));
            molecule.AddBond(atoms[0].Id, bridge.Id).Style = BondStyle.Bold;
            molecule.AddBond(bridge.Id, atoms[3].Id).Style = BondStyle.Bold;
        }
        var document = new ChemicalDocument(Guid.NewGuid(), "Preview");
        document.AddMolecule(molecule);
        using (context.PushOpacity(opacity))
            Render(context, document, atom => atom.Position, null, null, null);
        for (var index = 0; index < sharedAtoms.Count; index++)
            DrawAtom(context, sharedAtoms[index], molecule, positions[index], true, sharedAtoms.Count == 1, false);
    }

    private static double NewmanInset(Molecule molecule, Guid atomId) => molecule.Projections.Any(item => item.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered && item.AtomIds[1] == atomId) ? 22 : 0;
    private static string BondLabel(Molecule molecule, Bond bond)
    {
        var attachment = molecule.Substituents.FirstOrDefault(item => item.BondId == bond.Id);
        if (attachment is null)
            return bond.StereoLabel;
        var ring = molecule.Rings.First(item => item.Id == attachment.RingId);
        var index = ring.AtomIds.ToList().IndexOf(attachment.AnchorAtomId);
        var role = ChairGeometry.AxialFace(ring.Template, index) == attachment.Face ? "ax" : "eq";
        return role + (attachment.Face == RingFace.Up ? " ↑" : " ↓");
    }

    private static bool HasEdge(Ring ring, Bond bond) => Enumerable.Range(0, ring.AtomIds.Count).Any(index =>
        ring.AtomIds[index] == bond.StartAtomId && ring.AtomIds[(index + 1) % ring.AtomIds.Count] == bond.EndAtomId
        || ring.AtomIds[index] == bond.EndAtomId && ring.AtomIds[(index + 1) % ring.AtomIds.Count] == bond.StartAtomId);

    private static bool IsCircleRing(Molecule molecule, Ring ring) => ring.Template == RingTemplate.Aromatic
        && molecule.Bonds.Count(bond => HasEdge(ring, bond) && bond.Order == BondOrder.Aromatic && bond.Style == BondStyle.Plain) == ring.AtomIds.Count;

    private static double DistanceToLine(Point point, Point2D start, Point2D end)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        return length < .001 ? 0 : Math.Abs(dx * (start.Y - point.Y) - (start.X - point.X) * dy) / length;
    }

    public void RenderBondPreview(DrawingContext context, Point2D start, Point2D end, BondOrder order, BondStyle style, BondKind kind = BondKind.Covalent)
    {
        using (context.PushOpacity(.5))
            bondRenderer.Draw(context, start, end, order, true, style: style, kind: kind);
    }

    private static bool IsImplicitCarbon(Atom atom) => AtomLabelRenderer.IsImplicitCarbon(atom);


    private void DrawAtom(
        DrawingContext context,
        Atom atom,
        Molecule molecule,
        Point2D position,
        bool connected,
        bool selected,
        bool pendingBond,
        bool hovered = false)
    {
        var center = new Point(position.X, position.Y);
        if (selected || pendingBond)
        {
            context.DrawEllipse(
                null,
                selected ? selectedAtomPen : pendingBondPen,
                center,
                HighlightRadius,
                HighlightRadius);
        }
        else if (hovered)
        {
            var radius = IsImplicitCarbon(atom) ? 10 : AtomLabelInset;
            context.DrawEllipse(null, hoverPen, center, radius, radius);
        }

        var alias = molecule.CollapsedGroup(atom.Id)?.Alias;
        if (alias is null && IsImplicitCarbon(atom))
        {
            // Keep an editing handle for a lone carbon or the current selection.
            if (!connected || selected || pendingBond || hovered)
            {
                var markerBrush = selected ? selectedAtomPen.Brush : pendingBond ? pendingBondPen.Brush : defaultAtomBrush;
                context.DrawEllipse(markerBrush, null, center, CarbonMarkerRadius, CarbonMarkerRadius);
            }

            return;
        }

        labelRenderer.Draw(context, atom, molecule, position, alias);
    }
}
