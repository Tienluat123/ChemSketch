using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;
using ChemSketch.Rendering;

namespace ChemSketch.Controls;

public sealed partial class MoleculeCanvas
{
    private readonly DiagramRenderer diagramRenderer = new();
    private IPointer? editingPointer;
    private Point editingScreenStart;
    private Point2D editingStart;
    private Point2D editingEnd;
    private Guid? editingStartAtomId;
    private Guid? editingEndAtomId;
    private DiagramItem? editingOriginal;
    private DiagramItem? editingPreview;
    private int editingEndpoint = -1;
    private bool editingBond;
    private bool editingMoved;
    public IReadOnlySet<Guid> SelectedAtomIds { get; set; } = new HashSet<Guid>();
    public Guid? SelectedDiagramItemId
    {
        get; set;
    }
    public RingTemplate RingTemplate
    {
        get; set;
    }
    public double RingRotation
    {
        get; set;
    }
    public BondOrder BondOrder { get; set; } = BondOrder.Single;
    public BondStyle BondStyle
    {
        get; set;
    }
    public BondKind BondKind
    {
        get; set;
    }
    public DiagramItemKind ReactionKind
    {
        get; set;
    }
    public event EventHandler<Guid>? FragmentSelectionRequested;
    public event EventHandler<Point2D>? FragmentMoveRequested;
    public event EventHandler<Guid>? DiagramSelectionRequested;
    public event EventHandler<DiagramItem>? DiagramEditRequested;
    public event EventHandler<(DiagramItem Item, bool KeepTool)>? DiagramPlacementRequested;
    public event EventHandler<(Guid? StartId, Guid? EndId, Point2D Start, Point2D End, bool KeepTool)>? BondExtensionRequested;

    private void CaptureEditing(PointerPressedEventArgs args, Point point)
    {
        editingPointer = args.Pointer;
        editingScreenStart = args.GetPosition(this);
        editingStart = new(point.X, point.Y);
        editingMoved = false;
        args.Pointer.Capture(this);
    }

    private void BeginBondGesture(PointerPressedEventArgs args, Point point)
    {
        CaptureEditing(args, point);
        editingBond = true;
        var atom = MoleculeHitTester.FindAtom(Document, point);
        editingStartAtomId = atom?.Id;
        if (atom is null && PendingBondStartAtomId is Guid pending)
        {
            atom = Document?.Molecules.SelectMany(molecule => molecule.Atoms).FirstOrDefault(atom => atom.Id == pending);
            editingStartAtomId = atom?.Id;
        }
        editingStart = atom?.Position ?? new(point.X, point.Y);
        editingEnd = new(editingStart.X + 72, editingStart.Y);
    }

    private void UpdateBondEnd(Point point)
    {
        var atom = MoleculeHitTester.FindAtom(Document, point);
        editingEndAtomId = atom?.Id;
        if (atom is not null)
        {
            editingEnd = atom.Position;
            return;
        }
        var angle = Math.Atan2(point.Y - editingStart.Y, point.X - editingStart.X);
        angle = Math.Round(angle / (Math.PI / 6)) * (Math.PI / 6);
        editingEnd = new(editingStart.X + 72 * Math.Cos(angle), editingStart.Y + 72 * Math.Sin(angle));
    }

    private void BeginDiagramPlacement(PointerPressedEventArgs args, Point point)
    {
        if (ReactionKind is DiagramItemKind.Text or DiagramItemKind.Plus)
        {
            DiagramPlacementRequested?.Invoke(this, (new DiagramItem(Guid.NewGuid(), ReactionKind,
                new(point.X, point.Y), new(point.X, point.Y), ReactionKind == DiagramItemKind.Text ? "Văn bản" : ""), args.KeyModifiers.HasFlag(KeyModifiers.Shift)));
            return;
        }
        CaptureEditing(args, point);
        editingPreview = new DiagramItem(Guid.NewGuid(), ReactionKind, editingStart, new(editingStart.X + 144, editingStart.Y));
        if (editingPreview.IsElectronFlow)
        {
            var endpoint = MechanismEndpoint(point);
            editingPreview.Start = endpoint.Position;
            editingPreview.StartAnchor = endpoint.Anchor;
            editingPreview.Bend = .35;
        }
    }

    private void BeginDiagramMove(PointerPressedEventArgs args, Point point, DiagramItem item)
    {
        CaptureEditing(args, point);
        editingOriginal = MechanismGeometry.Resolve(Document, item);
        editingPreview = editingOriginal.DeepClone();
        editingEndpoint = -1;
        if (item.Kind is DiagramItemKind.Arrow or DiagramItemKind.EquilibriumArrow)
        {
            if (Distance(item.Start, point) < 12)
                editingEndpoint = 0;
            else if (Distance(item.End, point) < 12)
                editingEndpoint = 1;
        }
    }

    private bool HandleEditingMove(PointerEventArgs args)
    {
        if (editingPointer is null || args.Pointer != editingPointer)
            return false;
        if (args.Pointer.Captured != this || !args.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            CancelEditing();
            return true;
        }
        UpdateEditing(args.GetPosition(this));
        args.Handled = true;
        return true;
    }

    private void UpdateEditing(Point screen)
    {
        if (Math.Pow(screen.X - editingScreenStart.X, 2) + Math.Pow(screen.Y - editingScreenStart.Y, 2) >= DragThreshold * DragThreshold)
            editingMoved = true;
        var point = viewport.ToDocument(screen);
        if (editingSelectionBox)
            editingEnd = new(point.X, point.Y);
        else if (editingBond)
        {
            if (editingMoved || PendingBondStartAtomId.HasValue)
                UpdateBondEnd(point);
        }
        else if (editingOriginal is { IsElectronFlow: true })
            UpdateMechanismEdit(point);
        else if (editingOriginal is not null)
        {
            var delta = new Point2D(point.X - editingStart.X, point.Y - editingStart.Y);
            editingPreview = editingOriginal.DeepClone();
            if (editingEndpoint != 1)
                editingPreview.Start = MolecularGraph.Translate(editingOriginal.Start, delta);
            if (editingEndpoint != 0)
                editingPreview.End = MolecularGraph.Translate(editingOriginal.End, delta);
        }
        else if (editingPreview is not null && editingMoved)
        {
            if (editingPreview.IsElectronFlow)
            {
                var endpoint = MechanismEndpoint(point);
                editingPreview.End = endpoint.Position;
                editingPreview.EndAnchor = endpoint.Anchor;
            }
            else editingPreview.End = new(point.X, point.Y);
        }
        InvalidateVisual();
    }

    private bool HandleEditingRelease(PointerReleasedEventArgs args)
    {
        if (args.Pointer != editingPointer || editingPointer is null || args.InitialPressMouseButton != MouseButton.Left)
            return false;
        UpdateEditing(args.GetPosition(this));
        var box = editingSelectionBox;
        var rectangle = SelectionRectangle();
        var bond = editingBond;
        var moved = editingMoved;
        var first = editingStartAtomId;
        var second = editingEndAtomId;
        var start = editingStart;
        var end = editingEnd;
        var original = editingOriginal;
        var preview = editingPreview;
        var keep = args.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var pending = PendingBondStartAtomId;
        CancelEditing();
        if (box)
        {
            if (moved)
                AtomSetSelectionRequested?.Invoke(this, Document?.Molecules.SelectMany(molecule => molecule.Atoms.Where(atom => molecule.IsAtomVisible(atom.Id)))
                .Where(atom => rectangle.Contains(new Point(atom.Position.X, atom.Position.Y))).Select(atom => atom.Id).ToArray() ?? []);
        }
        else if (bond)
        {
            if (moved || !first.HasValue || pending.HasValue && second is null)
            {
                if (first != second || !first.HasValue)
                    BondExtensionRequested?.Invoke(this, (first, second, start, end, keep));
            }
            else if (first is Guid atomId)
                BondAtomSelectionRequested?.Invoke(this, (atomId, keep));
        }
        else if (preview is not null)
        {
            if (original is not null)
            {
                if (moved)
                    DiagramEditRequested?.Invoke(this, preview);
            }
            else if (!preview.IsElectronFlow || moved && Distance(preview.Start, new Point(preview.End.X, preview.End.Y)) >= 8)
                DiagramPlacementRequested?.Invoke(this, (preview, keep));
        }
        args.Handled = true;
        return true;
    }

    private void RenderEditingPreview(DrawingContext context)
    {
        if (editingBond && (editingMoved || !editingStartAtomId.HasValue || PendingBondStartAtomId.HasValue))
            renderer.RenderBondPreview(context, editingStart, editingEnd, BondOrder, BondStyle, BondKind);
        else if (editingPreview is not null && editingOriginal is null)
            using (context.PushOpacity(.5))
                diagramRenderer.Render(context, editingPreview, document: Document);
    }

    private void CancelEditing()
    {
        var pointer = editingPointer;
        editingPointer = null;
        editingOriginal = null;
        editingPreview = null;
        editingSelectionBox = false;
        editingBond = false;
        editingMoved = false;
        editingStartAtomId = null;
        editingEndAtomId = null;
        editingEndpoint = -1;
        if (pointer?.Captured == this)
            pointer.Capture(null);
        InvalidateVisual();
    }
    private static double Distance(Point2D position, Point point) => Math.Sqrt(Math.Pow(position.X - point.X, 2) + Math.Pow(position.Y - point.Y, 2));
}
