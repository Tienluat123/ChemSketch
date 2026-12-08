using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;

namespace ChemSketch.Controls;

public sealed partial class MoleculeCanvas
{
    private bool editingSelectionBox;
    public FunctionalGroupKind FunctionalGroup
    {
        get; set;
    }
    public ProjectionKind ProjectionKind
    {
        get; set;
    }
    public event EventHandler<(Point2D Position, Guid? ParentId, bool KeepTool)>? FunctionalGroupPlacementRequested;
    public event EventHandler<(Point2D Position, bool KeepTool)>? ProjectionPlacementRequested;
    public event EventHandler<Guid>? ToggleAtomSelectionRequested;
    public event EventHandler<IReadOnlyCollection<Guid>>? AtomSetSelectionRequested;

    private bool HandleTemplatePlacement(PointerPressedEventArgs args, Point point)
    {
        if (Tool == CanvasTool.Group)
        {
            var placement = GroupPosition(point);
            FunctionalGroupPlacementRequested?.Invoke(this, (placement.Position, placement.ParentId, args.KeyModifiers.HasFlag(KeyModifiers.Shift)));
        }
        else if (Tool == CanvasTool.Projection)
            ProjectionPlacementRequested?.Invoke(this, (new(point.X, point.Y), args.KeyModifiers.HasFlag(KeyModifiers.Shift)));
        else
            return false;
        args.Handled = true;
        return true;
    }

    private (Point2D Position, Guid? ParentId) GroupPosition(Point point)
    {
        var atom = MoleculeHitTester.FindAtom(Document, point);
        if (atom is null)
            return (new(point.X, point.Y), null);
        var dx = point.X - atom.Position.X;
        var dy = point.Y - atom.Position.Y;
        if (dx * dx + dy * dy < 36)
        {
            var molecule = Document!.Molecules.First(candidate => candidate.ContainsAtom(atom.Id));
            var neighbors = molecule.Bonds.Where(bond => bond.IsStructural && (bond.StartAtomId == atom.Id || bond.EndAtomId == atom.Id))
                .Select(bond => molecule.Atoms.First(candidate => candidate.Id == (bond.StartAtomId == atom.Id ? bond.EndAtomId : bond.StartAtomId))).ToArray();
            dx = neighbors.Length == 0 ? 1 : atom.Position.X - neighbors.Average(neighbor => neighbor.Position.X);
            dy = neighbors.Length == 0 ? 0 : atom.Position.Y - neighbors.Average(neighbor => neighbor.Position.Y);
        }
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < .001)
        {
            dx = 1;
            dy = 0;
            length = 1;
        }
        return (new(atom.Position.X + dx / length * 72, atom.Position.Y + dy / length * 72), atom.Id);
    }

    private void RenderTemplatePreview(DrawingContext context)
    {
        if (editingSelectionBox)
        {
            var rect = SelectionRectangle();
            context.FillRectangle(new SolidColorBrush(Color.FromArgb(24, 76, 154, 255)), rect);
            context.DrawRectangle(new Pen(new SolidColorBrush(Color.Parse("#4C9AFF")), 1), rect);
            return;
        }
        if (IsPanMode || pointerPosition is not Point screen)
            return;
        var point = viewport.ToDocument(screen);
        if (Tool == CanvasTool.Group)
        {
            var placement = GroupPosition(point);
            using (context.PushOpacity(.45))
            {
                if (placement.ParentId is Guid id)
                {
                    var anchor = Document!.Molecules.SelectMany(molecule => molecule.Atoms).First(atom => atom.Id == id);
                    context.DrawLine(new Pen(Appearance.Ink, Appearance.BondThickness), new Point(anchor.Position.X, anchor.Position.Y), new Point(placement.Position.X, placement.Position.Y));
                }
                var label = new TextLayout(FunctionalGroupCatalog.Get(FunctionalGroup).Alias, Appearance.AtomTypeface, Appearance.AtomFontSize, Appearance.Ink);
                label.Draw(context, new Point(placement.Position.X - label.Width / 2, placement.Position.Y - label.Height / 2));
            }
        }
        else if (Tool == CanvasTool.Projection)
        {
            var preview = new ChemicalDocument(Guid.NewGuid(), "Preview");
            preview.AddMolecule(ProjectionFactory.Create(ProjectionKind, new(point.X, point.Y), RingRotation));
            using (context.PushOpacity(.35))
                renderer.Render(context, preview, atom => atom.Position, null, null, null);
        }
    }
    private Rect SelectionRectangle() => new(new Point(Math.Min(editingStart.X, editingEnd.X), Math.Min(editingStart.Y, editingEnd.Y)), new Point(Math.Max(editingStart.X, editingEnd.X), Math.Max(editingStart.Y, editingEnd.Y)));
}
