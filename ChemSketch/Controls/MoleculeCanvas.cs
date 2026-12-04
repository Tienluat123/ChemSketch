using System;
using System.Linq;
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

public sealed partial class MoleculeCanvas : Control
{
    private const double DragThreshold = 3;
    private const double ScrollPanDistance = 50;
    public static readonly StyledProperty<IBrush> PaperBrushProperty = AvaloniaProperty.Register<MoleculeCanvas, IBrush>(nameof(PaperBrush), Brushes.White);
    public static readonly StyledProperty<IBrush> GridBrushProperty = AvaloniaProperty.Register<MoleculeCanvas, IBrush>(nameof(GridBrush), Brushes.LightGray);

    static MoleculeCanvas()
    {
        AffectsRender<MoleculeCanvas>(PaperBrushProperty, GridBrushProperty);
    }

    public IBrush PaperBrush { get => GetValue(PaperBrushProperty); set => SetValue(PaperBrushProperty, value); }
    public IBrush GridBrush { get => GetValue(GridBrushProperty); set => SetValue(GridBrushProperty, value); }
    private readonly MoleculeRenderer renderer = new();
    private readonly CanvasViewport viewport = new();
    private IPointer? panPointer;
    private Point lastPanPointerPosition;
    private Point? pointerPosition;
    private int ringSize = RingGeometry.DefaultSize;
    private ChemicalDocument? document;
    private CanvasTool tool = CanvasTool.Select;
    private Guid? draggingAtomId;
    private IPointer? dragPointer;
    private Point dragStartPointerPosition;
    private Point2D dragStartAtomPosition;
    private Point2D? dragPreviewPosition;
    private bool selectFragmentOnDrag;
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
            CancelEditing();
            CancelPan();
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
            CancelEditing();
            CancelPan();
            tool = value;
            UpdateCursor();
        }
    }

    public int RingSize
    {
        get => ringSize;
        set
        {
            RingGeometry.ValidateSize(value);
            if (ringSize == value)
            {
                return;
            }

            ringSize = value;
            InvalidateVisual();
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

            // Promoting the dragged anchor to a whole-Molecule selection keeps the gesture alive.
            if (draggingAtomId != value)
            {
                CancelDrag();
            }
            selectedAtomId = value;
        }
    }
    public Guid? PendingBondStartAtomId
    {
        get; set;
    }
    public Guid? SelectedBondId
    {
        get; set;
    }
    public double Zoom => viewport.Zoom;
    public Point2D ViewCenter
    {
        get
        {
            var point = viewport.ToDocument(new Point(Bounds.Width / 2, Bounds.Height / 2));
            return new(point.X, point.Y);
        }
    }
    public bool IsPanMode
    {
        get; private set;
    }
    public event EventHandler? ZoomChanged;
    public event EventHandler<Point2D>? AtomPlacementRequested;
    public event EventHandler<(Guid AtomId, bool KeepTool)>? AtomReplacementRequested;
    public event EventHandler<RingPlacement>? RingPlacementRequested;
    public event EventHandler<Guid?>? AtomSelectionRequested;
    public event EventHandler<Guid?>? BondSelectionRequested;
    public event EventHandler<(Guid AtomId, bool KeepTool)>? BondAtomSelectionRequested;
    public event EventHandler<(Guid AtomId, Point2D Position)>? AtomMoveRequested;

    public MoleculeCanvas()
    {
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Arrow);
        PointerPressed += HandlePointerPressed;
        PointerTouchPadGestureMagnify += HandleTouchPadMagnify;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var canvasBounds = new Rect(Bounds.Size);
        using var clip = context.PushClip(canvasBounds);
        context.FillRectangle(PaperBrush, canvasBounds);
        DrawGrid(context);

        using (context.PushTransform(viewport.Transform))
        {
            if (Document is not null)
            {
                var hover = GetHoverTarget();
                renderer.Render(context, Document, GetRenderedPosition, SelectedAtomId, SelectedBondId,
                    PendingBondStartAtomId, hover.AtomId, hover.BondId, SelectedAtomIds);
                foreach (var item in Document.DiagramItems)
                    diagramRenderer.Render(context, editingPreview?.Id == item.Id ? editingPreview : item, item.Id == SelectedDiagramItemId, Document, GetRenderedPosition);
            }

            if (Tool == CanvasTool.Ring && !IsPanMode && pointerPosition is Point screenPoint)
            {
                var point = viewport.ToDocument(screenPoint);
                var placement = RingPlacementResolver.Resolve(Document, point, RingSize, RingTemplate, RingRotation);
                renderer.RenderRingPreview(context, placement.Vertices, placement.SharedAtoms, placement.Template,
                    Document?.Molecules.SelectMany(molecule => molecule.Bonds).FirstOrDefault(bond => bond.Id == placement.BondId)?.Order ?? BondOrder.Single);
            }
            RenderEditingPreview(context);
            RenderMechanismAnchors(context);
            RenderTemplatePreview(context);
        }
    }

    public void CancelInteraction()
    {
        pointerPosition = null;
        CancelDrag();
        CancelEditing();
        EndPanMode();
    }

    public bool IsInteracting => draggingAtomId is not null || editingPointer is not null || panPointer is not null;

    // Inspector resizing changes the visible area, so reveal the selected point without editing data.
    public void EnsureDocumentPointVisible(Point2D position)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0 || IsInteracting)
        {
            return;
        }
        var screen = viewport.ToScreen(new Point(position.X, position.Y));
        var horizontalMargin = Math.Min(64, Bounds.Width / 4);
        var verticalMargin = Math.Min(64, Bounds.Height / 4);
        var targetX = Math.Clamp(screen.X, horizontalMargin, Bounds.Width - horizontalMargin);
        var targetY = Math.Clamp(screen.Y, verticalMargin, Bounds.Height - verticalMargin);
        viewport.PanBy(new Vector(targetX - screen.X, targetY - screen.Y));
        InvalidateVisual();
    }

    public void ResetZoom()
    {
        CancelDrag();
        CancelEditing();
        CancelPan();
        viewport.Reset();
        InvalidateVisual();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    public void FitToDrawing()
    {
        if (Document is null || ChemSketch.Rendering.Documents.DocumentDrawingBounds.Measure(Document) is not Rect bounds)
            return;
        CancelInteraction();
        viewport.Fit(bounds, Bounds.Size);
        InvalidateVisual();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    public void BeginPanMode()
    {
        if (IsPanMode)
        {
            return;
        }

        Focus();
        CancelDrag();
        CancelEditing();
        IsPanMode = true;
        UpdateCursor();
        InvalidateVisual();
    }

    public void EndPanMode()
    {
        IsPanMode = false;
        CancelPan();
        UpdateCursor();
        InvalidateVisual();
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        pointerPosition = null;
        EndPanMode();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        UpdatePointerPosition(e.GetPosition(this));
        if (e.Delta.X == 0 && e.Delta.Y == 0)
        {
            return;
        }

        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != KeyModifiers.None)
        {
            if (e.Delta.Y != 0)
            {
                ZoomAt(e.GetPosition(this), Math.Pow(1.1, e.Delta.Y));
            }
        }
        else if (draggingAtomId is null && panPointer is null && editingPointer is null)
        {
            // Wheel deltas use scroll units; convert both axes to screen distance.
            viewport.PanBy(e.Delta * ScrollPanDistance);
            InvalidateVisual();
        }

        e.Handled = true;
    }

    private void HandleTouchPadMagnify(object? sender, PointerDeltaEventArgs args)
    {
        // Native trackpad magnification is an incremental change: 0.1 means 10% larger.
        ZoomAt(args.GetPosition(this), 1 + args.Delta.Y);
        args.Handled = true;
    }

    private void ZoomAt(Point screenAnchor, double zoomFactor)
    {
        UpdatePointerPosition(screenAnchor);
        // Keep the viewport stable until the current drag finishes.
        if (draggingAtomId is null && panPointer is null && editingPointer is null && viewport.ZoomAt(screenAnchor, zoomFactor))
        {
            InvalidateVisual();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void HandlePointerPressed(object? sender, PointerPressedEventArgs args)
    {
        if (!args.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        Focus();
        var screenPoint = args.GetPosition(this);
        UpdatePointerPosition(screenPoint);
        if (IsPanMode)
        {
            if (args.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                CancelPan();
                panPointer = args.Pointer;
                lastPanPointerPosition = screenPoint;
                args.Pointer.Capture(this);
            }

            args.Handled = true;
            return;
        }

        var point = viewport.ToDocument(screenPoint);
        if (HandleTemplatePlacement(args, point))
            return;
        if (Tool == CanvasTool.Select)
        {
            if (!args.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            CancelDrag();
            if (TryBeginMechanismInteraction(args, point)) return;
            var atom = MoleculeHitTester.FindAtom(Document, point);
            if (atom is not null)
            {
                if ((args.KeyModifiers & (KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Meta)) != 0)
                {
                    ToggleAtomSelectionRequested?.Invoke(this, atom.Id);
                    args.Handled = true;
                    return;
                }
                if (args.ClickCount >= 2)
                    FragmentSelectionRequested?.Invoke(this, atom.Id);
                else if (SelectedAtomIds.Count <= 1 || !SelectedAtomIds.Contains(atom.Id))
                    AtomSelectionRequested?.Invoke(this, atom.Id);
                BeginAtomDrag(args, atom);
            }
            else
            {
                var bond = MoleculeHitTester.FindBond(Document, point);
                if (bond is not null)
                {
                    var selectionContainsBond = SelectedAtomIds.Contains(bond.StartAtomId)
                        && SelectedAtomIds.Contains(bond.EndAtomId);
                    if (args.ClickCount >= 2 && bond.IsStructural)
                    {
                        FragmentSelectionRequested?.Invoke(this, bond.StartAtomId);
                    }
                    else if (!selectionContainsBond)
                    {
                        BondSelectionRequested?.Invoke(this, bond.Id);
                    }

                    if (bond.IsStructural)
                    {
                        var anchor = Document!.Molecules.SelectMany(molecule => molecule.Atoms)
                            .First(candidate => candidate.Id == bond.StartAtomId);
                        BeginAtomDrag(args, anchor, selectWholeFragment: !selectionContainsBond && args.ClickCount < 2);
                    }
                }
                else if (Document?.DiagramItems.LastOrDefault(item => DiagramRenderer.Hit(item, point, Document)) is { } item)
                {
                    DiagramSelectionRequested?.Invoke(this, item.Id);
                    BeginDiagramMove(args, point, item);
                }
                else if ((args.KeyModifiers & (KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Meta)) == 0
                    && MoleculeHitTester.FindEnclosingRing(Document, point) is { } ring)
                {
                    var anchor = Document!.Molecules.SelectMany(molecule => molecule.Atoms)
                        .First(candidate => candidate.Id == ring.AtomIds[0]);
                    if (!ring.AtomIds.All(SelectedAtomIds.Contains))
                    {
                        FragmentSelectionRequested?.Invoke(this, anchor.Id);
                    }
                    BeginAtomDrag(args, anchor);
                }
                else
                {
                    BondSelectionRequested?.Invoke(this, null);
                    CaptureEditing(args, point);
                    editingSelectionBox = true;
                    editingEnd = editingStart;
                }
            }

            args.Handled = true;
            return;
        }

        if (Tool == CanvasTool.Bond)
        {
            BeginBondGesture(args, point);
            args.Handled = true;
            return;
        }
        if (Tool == CanvasTool.Reaction)
        {
            BeginDiagramPlacement(args, point);
            args.Handled = true;
            return;
        }

        if (Tool == CanvasTool.Ring)
        {
            if (args.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                var placement = RingPlacementResolver.Resolve(Document, point, RingSize, RingTemplate, RingRotation)
                    with
                {
                    KeepTool = (args.KeyModifiers & KeyModifiers.Shift) != 0
                };
                RingPlacementRequested?.Invoke(this, placement);
                args.Handled = true;
            }

            return;
        }

        var existingAtom = MoleculeHitTester.FindAtom(Document, point);
        if (existingAtom is not null)
        {
            AtomReplacementRequested?.Invoke(this, (existingAtom.Id, (args.KeyModifiers & KeyModifiers.Shift) != 0));
        }
        else
        {
            AtomPlacementRequested?.Invoke(this, new Point2D(point.X, point.Y));
        }

        args.Handled = true;
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        UpdatePointerPosition(e.GetPosition(this));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        pointerPosition = null;
        InvalidateVisual();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        UpdatePointerPosition(e.GetPosition(this));
        if (panPointer is not null && e.Pointer == panPointer)
        {
            if (e.Pointer.Captured != this || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                CancelPan();
                return;
            }

            UpdatePan(e.GetPosition(this));
            e.Handled = true;
            return;
        }

        if (HandleEditingMove(e))
            return;

        if (draggingAtomId is null || e.Pointer != dragPointer)
        {
            return;
        }

        if (e.Pointer.Captured != this || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            CancelDrag();
            return;
        }

        UpdateDragPreview(e.GetPosition(TopLevel.GetTopLevel(this)));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        UpdatePointerPosition(e.GetPosition(this));
        if (panPointer is not null && e.Pointer == panPointer && e.InitialPressMouseButton == MouseButton.Left)
        {
            UpdatePan(e.GetPosition(this));
            CancelPan();
            e.Handled = true;
            return;
        }

        if (HandleEditingRelease(e))
            return;

        if (draggingAtomId is Guid atomId && e.Pointer == dragPointer
            && e.InitialPressMouseButton == MouseButton.Left)
        {
            UpdateDragPreview(e.GetPosition(TopLevel.GetTopLevel(this)));
            var position = dragPreviewPosition;
            var origin = dragStartAtomPosition;
            var group = SelectedAtomIds.Count > 1;
            CancelDrag();
            if (position is Point2D destination)
            {
                if (group)
                    FragmentMoveRequested?.Invoke(this, new Point2D(destination.X - origin.X, destination.Y - origin.Y));
                else
                    AtomMoveRequested?.Invoke(this, (atomId, destination));
            }

            e.Handled = true;
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer == editingPointer)
            CancelEditing();
        if (e.Pointer == panPointer)
        {
            CancelPan();
        }

        if (e.Pointer == dragPointer)
        {
            CancelDrag();
        }
    }

    private (Guid? AtomId, Guid? BondId) GetHoverTarget()
    {
        if (IsPanMode || editingPointer is not null || draggingAtomId is not null || Tool is CanvasTool.Ring or CanvasTool.Reaction || pointerPosition is not Point screenPoint)
        {
            return (null, null);
        }

        var point = viewport.ToDocument(screenPoint);
        var atom = MoleculeHitTester.FindAtom(Document, point);
        var bond = atom is null && Tool == CanvasTool.Select ? MoleculeHitTester.FindBond(Document, point) : null;
        return (atom?.Id, bond?.Id);
    }

    private void UpdatePointerPosition(Point screenPoint)
    {
        pointerPosition = new Rect(Bounds.Size).Contains(screenPoint) ? screenPoint : null;
        InvalidateVisual();
    }

    private void UpdatePan(Point screenPoint)
    {
        viewport.PanBy(screenPoint - lastPanPointerPosition);
        lastPanPointerPosition = screenPoint;
        InvalidateVisual();
    }

    private void CancelPan()
    {
        var pointer = panPointer;
        panPointer = null;
        if (pointer?.Captured == this)
        {
            pointer.Capture(null);
        }
    }

    private void UpdateCursor()
    {
        var cursorType = IsPanMode
            ? StandardCursorType.Hand
            : tool == CanvasTool.Select ? StandardCursorType.Arrow : StandardCursorType.Cross;
        Cursor = new Cursor(cursorType);
    }

    private void BeginAtomDrag(PointerPressedEventArgs args, Atom anchor, bool selectWholeFragment = false)
    {
        draggingAtomId = anchor.Id;
        dragPointer = args.Pointer;
        // Window coordinates stay stable when selection changes the toolbar or inspector layout.
        dragStartPointerPosition = args.GetPosition(TopLevel.GetTopLevel(this));
        dragStartAtomPosition = anchor.Position;
        selectFragmentOnDrag = selectWholeFragment;
        args.Pointer.Capture(this);
    }

    private void UpdateDragPreview(Point point)
    {
        var deltaX = point.X - dragStartPointerPosition.X;
        var deltaY = point.Y - dragStartPointerPosition.Y;
        dragPreviewPosition = deltaX * deltaX + deltaY * deltaY >= DragThreshold * DragThreshold
            ? new Point2D(dragStartAtomPosition.X + deltaX / Zoom, dragStartAtomPosition.Y + deltaY / Zoom)
            : null;
        if (dragPreviewPosition is not null && selectFragmentOnDrag && draggingAtomId is Guid anchorId)
        {
            selectFragmentOnDrag = false;
            FragmentSelectionRequested?.Invoke(this, anchorId);
        }
        InvalidateVisual();
    }

    private void CancelDrag()
    {
        var pointer = dragPointer;
        draggingAtomId = null;
        dragPointer = null;
        dragPreviewPosition = null;
        selectFragmentOnDrag = false;
        if (pointer?.Captured == this)
        {
            pointer.Capture(null);
        }

        InvalidateVisual();
    }

    private Point2D GetRenderedPosition(Atom atom)
    {
        var coupled = draggingAtomId is Guid id ? Document?.Molecules.FirstOrDefault(molecule => molecule.ContainsAtom(id))?.CoupledAtoms(id) : null;
        if (dragPreviewPosition is Point2D preview && (atom.Id == draggingAtomId || coupled?.Contains(atom.Id) == true || SelectedAtomIds.Count > 1 && SelectedAtomIds.Contains(atom.Id)))
            return new Point2D(atom.Position.X + preview.X - dragStartAtomPosition.X, atom.Position.Y + preview.Y - dragStartAtomPosition.Y);
        return atom.Position;
    }

    private void DrawGrid(DrawingContext context)
    {
        var gridPen = new Pen(GridBrush, 1);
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
