using System;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Rendering.Atoms;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Rendering.Documents;

public static class DocumentDrawingBounds
{
    public static Rect? Measure(ChemicalDocument document, DrawingStyle? style = null)
    {
        style ??= DrawingStyle.Default;
        Rect? result = null;
        void Include(Rect area) => result = result?.Union(area) ?? area;
        var labels = new AtomLabelRenderer(style: style);
        foreach (var molecule in document.Molecules)
        {
            foreach (var atom in molecule.Atoms.Where(atom => molecule.IsAtomVisible(atom.Id)))
            {
                var alias = molecule.CollapsedGroup(atom.Id)?.Alias;
                Include(alias is null && AtomLabelRenderer.IsImplicitCarbon(atom)
                    ? new Rect(atom.Position.X - 4, atom.Position.Y - 4, 8, 8)
                    : labels.Bounds(atom, molecule, atom.Position, alias).Inflate(3));
            }
            foreach (var projection in molecule.Projections.Where(item => item.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered))
            {
                var center = molecule.Atoms.First(atom => atom.Id == projection.AtomIds[1]).Position;
                Include(new Rect(center.X - 25, center.Y - 25, 50, 50));
            }
            foreach (var bond in molecule.Bonds.Where(bond => bond.StereoLabel.Length > 0 || molecule.Substituents.Any(item => item.BondId == bond.Id)))
            {
                var start = molecule.Atoms.First(atom => atom.Id == bond.StartAtomId).Position;
                var end = molecule.Atoms.First(atom => atom.Id == bond.EndAtomId).Position;
                var text = new TextLayout("(" + MoleculeRenderer.BondLabel(molecule, bond) + ")", style.AtomTypeface, style.SmallFontSize, style.Ink);
                Include(new Rect((start.X + end.X) / 2 - text.Width / 2, (start.Y + end.Y) / 2 - text.Height - 8, text.Width, text.Height).Inflate(3));
            }
            foreach (var bracket in molecule.Brackets)
            {
                Rect? area = null;
                foreach (var atom in molecule.Atoms.Where(atom => bracket.AtomIds.Contains(atom.Id) && molecule.IsAtomVisible(atom.Id)))
                {
                    var bounds = labels.Bounds(atom, molecule, atom.Position, molecule.CollapsedGroup(atom.Id)?.Alias);
                    area = area?.Union(bounds) ?? bounds;
                }
                if (area is Rect boundsArea)
                {
                    var text = new TextLayout(bracket.RepeatLabel + " " + bracket.Charge, style.AtomTypeface, style.ConditionFontSize, style.Ink);
                    Include(new Rect(boundsArea.Left - 30, boundsArea.Top - 36, boundsArea.Width + 65 + text.Width, boundsArea.Height + 72));
                }
            }
        }
        foreach (var item in document.DiagramItems)
            Include(DiagramRenderer.Bounds(item, document, style));
        return result?.Inflate(12);
    }
}
