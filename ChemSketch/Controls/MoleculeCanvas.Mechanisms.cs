using System;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;
using ChemSketch.Rendering;

namespace ChemSketch.Controls;

public sealed partial class MoleculeCanvas
{
    public bool SnapMechanismAnchors { get; set; } = true;

    private (Point2D Position, DiagramAnchor? Anchor) MechanismEndpoint(Point point)
    {
        var position = new Point2D(point.X, point.Y);
        if (!SnapMechanismAnchors || Document is null)
            return (position, null);
        if (MoleculeHitTester.FindAtom(Document, point)is { } atom)
        {
            var molecule = Document.Molecules.First(molecule => molecule.Atoms.Any(candidate => candidate.Id == atom.Id));
            var reference = molecule.Bonds.Where(bond => bond.IsStructural && (bond.StartAtomId == atom.Id || bond.EndAtomId == atom.Id))
                .OrderBy(bond => bond.Id).FirstOrDefault();
            var other = reference is null ? null : molecule.Atoms.First(candidate => candidate.Id == (reference.StartAtomId == atom.Id ? reference.EndAtomId : reference.StartAtomId));
            var unit = other is null ? new Point2D(1, 0) : MechanismGeometry.Unit(atom.Position, other.Position);
            var dx = point.X - atom.Position.X;
            var dy = point.Y - atom.Position.Y;
            var offset = dx * dx + dy * dy < 100 ? default : new Point2D(dx * unit.X + dy * unit.Y, -dx * unit.Y + dy * unit.X);
            var anchor = new DiagramAnchor(DiagramAnchorKind.Atom, atom.Id, offset, ReferenceBondId: reference?.Id);
            return (MechanismGeometry.ResolveAnchor(Document, anchor)!.Value, anchor);
        }

        if (MoleculeHitTester.FindBond(Document, point)is { } bond)
        {
            var atoms = Document.Molecules.SelectMany(molecule => molecule.Atoms).ToDictionary(atom => atom.Id);
            var start = atoms[bond.StartAtomId].Position;
            var end = atoms[bond.EndAtomId].Position;
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            var squared = dx * dx + dy * dy;
            var fraction = squared < 1e-9 ? .5 : Math.Clamp(((point.X - start.X) * dx + (point.Y - start.Y) * dy) / squared, 0, 1);
            var anchor = new DiagramAnchor(DiagramAnchorKind.Bond, bond.Id, default, fraction);
            return (MechanismGeometry.ResolveAnchor(Document, anchor)!.Value, anchor);
        }

        return (position, null);
    }

    private bool TryBeginMechanismInteraction(PointerPressedEventArgs args, Point point)
    {
        var item = Document?.DiagramItems.FirstOrDefault(item => item.Id == SelectedDiagramItemId && item.IsElectronFlow);
        if (item is null)
            return false;
        var resolved = MechanismGeometry.Resolve(Document, item);
        var handles = new[]
        {
            resolved.Start,
            resolved.End,
            MechanismGeometry.Curve(resolved).At(.5)
        };
        for (var index = 0; index < handles.Length; index++)
            if (Distance(handles[index], point) <= 9 / viewport.Zoom)
            {
                BeginDiagramMove(args, point, item);
                editingEndpoint = index;
                args.Handled = true;
                return true;
            }

        if (DiagramRenderer.Hit(item, point, Document, Appearance))
        {
            BeginDiagramMove(args, point, item);
            args.Handled = true;
            return true;
        }

        return false;
    }

    private void UpdateMechanismEdit(Point point)
    {
        var original = MechanismGeometry.Resolve(Document, editingOriginal!);
        editingPreview = original.DeepClone();
        if (editingEndpoint == 2)
        {
            editingPreview.Bend = MechanismGeometry.BendThrough(original, new(point.X, point.Y));
        }
        else if (editingEndpoint is 0 or 1)
        {
            var endpoint = MechanismEndpoint(point);
            if (editingEndpoint == 0)
            {
                editingPreview.Start = endpoint.Position;
                editingPreview.StartAnchor = endpoint.Anchor;
            }
            else
            {
                editingPreview.End = endpoint.Position;
                editingPreview.EndAnchor = endpoint.Anchor;
            }
        }
        else
        {
            var delta = new Point2D(point.X - editingStart.X, point.Y - editingStart.Y);
            editingPreview.Start = MolecularGraph.Translate(original.Start, delta);
            editingPreview.End = MolecularGraph.Translate(original.End, delta);
            editingPreview.StartAnchor = editingPreview.EndAnchor = null;
        }
    }

    private void RenderMechanismAnchors(DrawingContext context)
    {
        if (editingPreview is not { IsElectronFlow: true } item)
            return;
        var resolved = MechanismGeometry.Resolve(Document, item);
        var pen = new Pen(new SolidColorBrush(Color.Parse("#4C9AFF")), 1.5);
        if (item.StartAnchor is not null)
            context.DrawEllipse(null, pen, new Point(resolved.Start.X, resolved.Start.Y), 8, 8);
        if (item.EndAnchor is not null)
            context.DrawEllipse(null, pen, new Point(resolved.End.X, resolved.End.Y), 8, 8);
    }
}
