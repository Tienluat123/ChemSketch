using System;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Rendering;

public sealed class MoleculeRenderer
{
    private const double AtomRadius = 18;
    private const double HighlightRadius = 24;
    private const double BondLineSpacing = 6;
    private readonly Pen bondPen = new(new SolidColorBrush(Color.Parse("#27343E")), 3);
    private readonly Pen selectedBondPen = new(new SolidColorBrush(Color.Parse("#4C9AFF")), 3);
    private readonly Pen atomOutlinePen = new(Brushes.White, 3);
    private readonly Pen selectedAtomPen = new(new SolidColorBrush(Color.Parse("#4C9AFF")), 2);
    private readonly Pen pendingBondPen = new(new SolidColorBrush(Color.Parse("#E1A74D")), 2);
    private readonly IBrush oxygenBrush = new SolidColorBrush(Color.Parse("#D96B62"));
    private readonly IBrush nitrogenBrush = new SolidColorBrush(Color.Parse("#5484B8"));
    private readonly IBrush sulfurBrush = new SolidColorBrush(Color.Parse("#D1A447"));
    private readonly IBrush defaultAtomBrush = new SolidColorBrush(Color.Parse("#344653"));

    public void Render(
        DrawingContext context,
        ChemicalDocument document,
        Func<Atom, Point2D> getPosition,
        Guid? selectedAtomId,
        Guid? selectedBondId,
        Guid? pendingBondStartAtomId)
    {
        foreach (var molecule in document.Molecules)
        {
            var positionsById = molecule.Atoms.ToDictionary(atom => atom.Id, getPosition);
            foreach (var bond in molecule.Bonds)
            {
                if (positionsById.TryGetValue(bond.StartAtomId, out var start)
                    && positionsById.TryGetValue(bond.EndAtomId, out var end))
                {
                    DrawBond(context, start, end, bond.Order, bond.Id == selectedBondId);
                }
            }

            foreach (var atom in molecule.Atoms)
            {
                DrawAtom(
                    context,
                    atom,
                    positionsById[atom.Id],
                    atom.Id == selectedAtomId,
                    atom.Id == pendingBondStartAtomId);
            }
        }
    }

    private void DrawBond(DrawingContext context, Point2D start, Point2D end, BondOrder order, bool selected)
    {
        var deltaX = end.X - start.X;
        var deltaY = end.Y - start.Y;
        var length = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
        if (!double.IsFinite(length) || length < 0.001)
        {
            return;
        }

        var lineCount = order switch
        {
            BondOrder.Double => 2,
            BondOrder.Triple => 3,
            _ => 1
        };

        // Offset strokes perpendicular to the bond, centered around its original line.
        var centerLine = (lineCount - 1) / 2d;
        for (var lineIndex = 0; lineIndex < lineCount; lineIndex++)
        {
            var distance = (lineIndex - centerLine) * BondLineSpacing;
            var offsetX = -deltaY / length * distance;
            var offsetY = deltaX / length * distance;
            context.DrawLine(
                selected ? selectedBondPen : bondPen,
                new Point(start.X + offsetX, start.Y + offsetY),
                new Point(end.X + offsetX, end.Y + offsetY));
        }
    }

    private void DrawAtom(
        DrawingContext context,
        Atom atom,
        Point2D position,
        bool selected,
        bool pendingBond)
    {
        var center = new Point(position.X, position.Y);
        var fill = atom.Element.Symbol switch
        {
            "O" => oxygenBrush,
            "N" => nitrogenBrush,
            "S" => sulfurBrush,
            _ => defaultAtomBrush
        };

        context.DrawEllipse(fill, atomOutlinePen, center, AtomRadius, AtomRadius);
        if (selected || pendingBond)
        {
            context.DrawEllipse(
                null,
                selected ? selectedAtomPen : pendingBondPen,
                center,
                HighlightRadius,
                HighlightRadius);
        }

        var text = new TextLayout(
            atom.Element.Symbol,
            Typeface.Default,
            13,
            Brushes.White,
            TextAlignment.Center,
            TextWrapping.NoWrap);
        text.Draw(context, new Point(center.X - text.Width / 2, center.Y - text.Height / 2));
    }
}
