using System;
using System.Linq;
using Avalonia;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Rendering;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Input;

// Cùng thứ tự ưu tiên cho click và hover, kể cả điểm điều khiển mũi tên cơ chế.
public static class CanvasSelectionResolver
{
    public sealed record Target(Atom? Atom = null, Bond? Bond = null,
        DiagramItem? Item = null, Ring? Ring = null, int Handle = -1);

    public static Target Resolve(ChemicalDocument? document, Point point, DrawingStyle appearance,
        Guid? selectedDiagramId, double zoom, bool allowRing)
    {
        if (document is null) return new();
        var selected = document.DiagramItems.FirstOrDefault(item => item.Id == selectedDiagramId && item.IsElectronFlow);
        if (selected is not null)
        {
            var resolved = MechanismGeometry.Resolve(document, selected);
            var handles = new[] { resolved.Start, resolved.End, MechanismGeometry.Curve(resolved).At(.5) };
            for (var index = 0; index < handles.Length; index++)
            {
                var dx = handles[index].X - point.X;
                var dy = handles[index].Y - point.Y;
                if (dx * dx + dy * dy <= Math.Pow(9 / zoom, 2))
                    return new(Item: selected, Handle: index);
            }
            if (DiagramRenderer.Hit(selected, point, document, appearance)) return new(Item: selected);
        }
        if (MoleculeHitTester.FindAtom(document, point) is { } atom) return new(Atom: atom);
        if (MoleculeHitTester.FindBond(document, point) is { } bond) return new(Bond: bond);
        if (document.DiagramItems.LastOrDefault(item => DiagramRenderer.Hit(item, point, document, appearance)) is { } diagram)
        {
            var handle = -1;
            if (diagram.Kind is DiagramItemKind.Arrow or DiagramItemKind.EquilibriumArrow)
            {
                if (DistanceSquared(diagram.Start, point) < 144) handle = 0;
                else if (DistanceSquared(diagram.End, point) < 144) handle = 1;
            }
            return new(Item: diagram, Handle: handle);
        }
        return new(Ring: allowRing ? MoleculeHitTester.FindEnclosingRing(document, point) : null);
    }

    private static double DistanceSquared(Point2D start, Point end)
        => Math.Pow(start.X - end.X, 2) + Math.Pow(start.Y - end.Y, 2);
}
