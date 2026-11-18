using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;
using ChemSketch.Rendering;

namespace ChemSketch.Controls;

public sealed class MoleculeCanvas : Control
{
    private const double DragThreshold = 3;
    private readonly IBrush canvasBackground = new SolidColorBrush(Color.Parse("#FBFCFD"));
    private readonly MoleculeRenderer renderer = new();
    private readonly CanvasViewport viewport = new();
    private ChemicalDocument? document;
    private CanvasTool tool = CanvasTool.Atom;
    private Guid? draggingAtomId;
    private IPointer? dragPointer;
    private Point dragStartPointerPosition;
    private Point2D dragStartAtomPosition;
    private Point2D? dragPreviewPosition;
    private Guid? selectedAtomId;

    public ChemicalDocument? Document
    {
        get => document;
        set
        {
            if (ReferenceEquals(document, value))
            {
                return;
            }

            CancelDrag();
            document = value;
        }
    }

    public CanvasTool Tool
    {
        get => tool;
        set
        {
            if (tool == value)
            {
                return;
            }

            CancelDrag();
            tool = value;
            Cursor = new Cursor(tool == CanvasTool.Select ? StandardCursorType.Arrow : StandardCursorType.Cross);
        }
    }

    public Guid? SelectedAtomId
    {
        get => selectedAtomId;
        set
        {
            if (selectedAtomId == value)
            {
                return;
            }

            CancelDrag();
            selectedAtomId = value;
        }
    }
    public Guid? PendingBondStartAtomId { get; set; }
    public Guid? SelectedBondId { get; set; }
    public double Zoom => viewport.Zoom;
    public event EventHandler? ZoomChanged;
    public event EventHandler<Point2D>? AtomPlacementRequested;
    public event EventHandler<Guid?>? AtomSelectionRequested;
    public event EventHandler<Guid?>? BondSelectionRequested;
    public event EventHandler<Guid>? BondAtomSelectionRequested;
    public event EventHandler<(Guid AtomId, Point2D Position)>? AtomMoveRequested;

    public MoleculeCanvas()
    {
        Cursor = new Cursor(StandardCursorType.Cross);
        PointerPressed += HandlePointerPressed;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var canvasBounds = new Rect(Bounds.Size);
        using var clip = context.PushClip(canvasBounds);
        context.FillRectangle(canvasBackground, canvasBounds);
        DrawGrid(context);

        if (Document is null)
        {
            return;
        }

        using (context.PushTransform(viewport.Transform))
        {
            renderer.Render(context, Document, GetRenderedPosition, SelectedAtomId, SelectedBondId, PendingBondStartAtomId);
        }
    }

    public void ResetZoom()
    {
        CancelDrag();
        viewport.Reset();
        InvalidateVisual();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Delta.Y == 0)
        {
            return;
        }

        // Keep the viewport stable until the current atom drag finishes.
        if (draggingAtomId is null && viewport.ZoomAt(e.GetPosition(this), e.Delta.Y))
        {
            InvalidateVisual();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }

        e.Handled = true;
    }

    private void HandlePointerPressed(object? sender, PointerPressedEventArgs args)
    {
        var screenPoint = args.GetPosition(this);
        var point = viewport.ToDocument(screenPoint);
        if (Tool == CanvasTool.Select)
        {
            if (!args.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            CancelDrag();
            var atom = MoleculeHitTester.FindAtom(Document, point);
            if (atom is not null)
            {
                AtomSelectionRequested?.Invoke(this, atom.Id);
                draggingAtomId = atom.Id;
                dragPointer = args.Pointer;
                dragStartPointerPosition = screenPoint;
                dragStartAtomPosition = atom.Position;
                args.Pointer.Capture(this);
            }
            else
            {
                var bond = MoleculeHitTester.FindBond(Document, point);
                BondSelectionRequested?.Invoke(this, bond?.Id);
            }

            args.Handled = true;
            return;
        }

        if (Tool == CanvasTool.Bond)
        {
            var atom = MoleculeHitTester.FindAtom(Document, point);
            if (atom is not null)
            {
                BondAtomSelectionRequested?.Invoke(this, atom.Id);
            }

            return;
        }

        AtomPlacementRequested?.Invoke(this, new Point2D(point.X, point.Y));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (draggingAtomId is null || e.Pointer != dragPointer)
        {
            return;
        }

        if (e.Pointer.Captured != this || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            CancelDrag();
            return;
        }

        UpdateDragPreview(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (draggingAtomId is Guid atomId && e.Pointer == dragPointer
            && e.InitialPressMouseButton == MouseButton.Left)
        {
            UpdateDragPreview(e.GetPosition(this));
            var position = dragPreviewPosition;
            CancelDrag();
            if (position is Point2D destination)
            {
                AtomMoveRequested?.Invoke(this, (atomId, destination));
            }

            e.Handled = true;
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer == dragPointer)
        {
            CancelDrag();
        }
    }

    private void UpdateDragPreview(Point point)
    {
        var deltaX = point.X - dragStartPointerPosition.X;
        var deltaY = point.Y - dragStartPointerPosition.Y;
        dragPreviewPosition = deltaX * deltaX + deltaY * deltaY >= DragThreshold * DragThreshold
            ? new Point2D(dragStartAtomPosition.X + deltaX / Zoom, dragStartAtomPosition.Y + deltaY / Zoom)
            : null;
        InvalidateVisual();
    }

    private void CancelDrag()
    {
        var pointer = dragPointer;
        draggingAtomId = null;
        dragPointer = null;
        dragPreviewPosition = null;
        if (pointer?.Captured == this)
        {
            pointer.Capture(null);
        }

        InvalidateVisual();
    }

    private Point2D GetRenderedPosition(Atom atom)
    {
        return atom.Id == draggingAtomId && dragPreviewPosition is Point2D preview
            ? preview
            : atom.Position;
    }

    private void DrawGrid(DrawingContext context)
    {
        var gridPen = new Pen(new SolidColorBrush(Color.Parse("#EDF0F2")), 1);
        var spacing = 24 * Zoom;
        var origin = viewport.ToScreen(new Point(20, 20));
        var firstX = origin.X - Math.Floor(origin.X / spacing) * spacing;
        var firstY = origin.Y - Math.Floor(origin.Y / spacing) * spacing;
        for (var x = firstX; x < Bounds.Width; x += spacing)
        {
            context.DrawLine(gridPen, new Point(x, 0), new Point(x, Bounds.Height));
        }

        for (var y = firstY; y < Bounds.Height; y += spacing)
        {
            context.DrawLine(gridPen, new Point(0, y), new Point(Bounds.Width, y));
        }
    }
}
