using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Input;
using ChemSketch.Rendering;

namespace ChemSketch.Controls;

public sealed partial class MoleculeCanvas
{
    public static readonly StyledProperty<IBrush> FeedbackBrushProperty =
        AvaloniaProperty.Register<MoleculeCanvas, IBrush>(nameof(FeedbackBrush), Brushes.Teal);
    public IBrush FeedbackBrush { get => GetValue(FeedbackBrushProperty); set => SetValue(FeedbackBrushProperty, value); }
    public Element PlacementElement { get; set; } = Element.Carbon;
    public string InteractionHint { get; private set; } = "";
    public event EventHandler? InteractionHintChanged;
    private readonly HashSet<Guid> feedbackAtoms = new();
    private Guid? feedbackBond;
    private Guid? feedbackDiagram;
    private KeyModifiers pointerModifiers;
    private StandardCursorType? feedbackCursor;

    private bool IsExtendingSelection => (pointerModifiers & (KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Meta)) != 0;
    private CanvasSelectionResolver.Target SelectionTarget(Point point) =>
        CanvasSelectionResolver.Resolve(Document, point, Appearance, SelectedDiagramItemId, Zoom, !IsExtendingSelection);

    // Pointer feedback stays on the canvas; it never executes a command or updates the document.
    public void RefreshInteractionFeedback()
    {
        feedbackAtoms.Clear();
        feedbackBond = null;
        feedbackDiagram = null;
        var hint = DefaultInteractionHint();
        var cursor = Tool == CanvasTool.Select ? StandardCursorType.Arrow : StandardCursorType.Cross;
        if (IsPanMode)
        {
            hint = "Kéo để di chuyển khung nhìn. Thả Space để trở lại công cụ.";
            cursor = StandardCursorType.Hand;
        }
        else if (draggingAtomId is Guid anchor)
        {
            IncludeMovedAtoms(anchor, SelectedAtomIds.Count > 1);
            hint = $"Đang di chuyển {feedbackAtoms.Count} Atom. Thả để áp dụng; Esc để hủy.";
            cursor = StandardCursorType.SizeAll;
        }
        else if (editingPointer is not null)
        {
            hint = editingSelectionBox ? "Kéo để chọn vùng. Thả để chọn; Esc để hủy."
                : editingBond ? "Thả để nối Bond; Esc để hủy."
                : "Thả để áp dụng thay đổi sơ đồ; Esc để hủy.";
        }
        else if (pointerPosition is Point screen)
        {
            (hint, cursor) = DescribePointer(viewport.ToDocument(screen));
        }
        if (cursor != feedbackCursor)
        {
            feedbackCursor = cursor;
            Cursor = new Cursor(cursor);
        }
        if (hint != InteractionHint)
        {
            InteractionHint = hint;
            InteractionHintChanged?.Invoke(this, EventArgs.Empty);
        }
        InvalidateVisual();
    }

    private (string, StandardCursorType) DescribePointer(Point point)
    {
        if (Tool == CanvasTool.Select) return DescribeSelection(SelectionTarget(point));
        var hint = DefaultInteractionHint();
        if (Tool == CanvasTool.Atom)
        {
            if (MoleculeHitTester.FindAtom(Document, point) is { } atom)
            {
                feedbackAtoms.Add(atom.Id);
                hint = atom.Element == PlacementElement ? $"Atom đã là {PlacementElement.Symbol}."
                    : $"Nhấp để thay {atom.Element.Symbol} bằng {PlacementElement.Symbol}.";
            }
            else hint = $"Nhấp để thêm {PlacementElement.Symbol}.";
        }
        else if (Tool == CanvasTool.Bond)
        {
            if (MoleculeHitTester.FindAtom(Document, point) is { } atom)
            {
                feedbackAtoms.Add(atom.Id);
                hint = PendingBondStartAtomId == atom.Id ? "Đã chọn Atom đầu tiên. Chọn Atom khác để nối."
                    : PendingBondStartAtomId.HasValue ? "Nhấp để nối tới Atom này." : "Nhấp chọn Atom đầu tiên, hoặc kéo để nối thêm.";
            }
        }
        else if (Tool == CanvasTool.Ring)
        {
            var placement = RingPlacementResolver.Resolve(Document, point, RingSize, RingTemplate, RingRotation);
            foreach (var atom in placement.SharedAtoms) feedbackAtoms.Add(atom.Id);
            feedbackBond = placement.BondId;
            hint = placement.BondId.HasValue ? "Nhấp để ghép Ring qua cạnh này. ←/→ để xoay."
                : placement.AtomId.HasValue ? "Nhấp để gắn Ring vào Atom này. ←/→ để xoay."
                : "Nhấp để đặt Ring mới. ←/→ để xoay.";
        }
        return (hint, StandardCursorType.Cross);
    }

    private (string, StandardCursorType) DescribeSelection(CanvasSelectionResolver.Target target)
    {
        if (target.Atom is { } atom)
        {
            if (IsExtendingSelection)
            {
                feedbackAtoms.Add(atom.Id);
                return ("Nhấp để thêm hoặc bỏ Atom khỏi vùng chọn.", StandardCursorType.Arrow);
            }
            var moveSelection = SelectedAtomIds.Count > 1 && SelectedAtomIds.Contains(atom.Id);
            IncludeMovedAtoms(atom.Id, moveSelection);
            return (moveSelection ? $"Kéo để di chuyển vùng chọn ({feedbackAtoms.Count} Atom)."
                : feedbackAtoms.Count > 1 ? "Kéo để di chuyển nhóm Atom gắn liền."
                : "Kéo để di chuyển Atom này. Nhấp đúp để chọn cả Molecule.", StandardCursorType.SizeAll);
        }
        if (target.Bond is { } bond)
        {
            feedbackBond = bond.Id;
            if (!bond.IsStructural) return ("Nhấp để chọn và chỉnh Bond này.", StandardCursorType.Arrow);
            var moveSelection = SelectedAtomIds.Contains(bond.StartAtomId) && SelectedAtomIds.Contains(bond.EndAtomId);
            IncludeMovedAtoms(bond.StartAtomId, moveSelection, wholeFragment: !moveSelection);
            return (moveSelection ? $"Kéo để di chuyển vùng chọn ({feedbackAtoms.Count} Atom)."
                : "Kéo cạnh để di chuyển cả Molecule. Nhấp để chỉnh Bond.", StandardCursorType.SizeAll);
        }
        if (target.Item is { } item)
        {
            feedbackDiagram = item.Id;
            return (target.Handle == 2 ? "Kéo để chỉnh độ cong mũi tên; Esc để hủy."
                : target.Handle >= 0 ? "Kéo để chỉnh đầu mũi tên; Esc để hủy."
                : "Kéo để di chuyển đối tượng sơ đồ. Nhấp để chỉnh thuộc tính.", StandardCursorType.SizeAll);
        }
        if (target.Ring is { } ring)
        {
            var moveSelection = ring.AtomIds.All(SelectedAtomIds.Contains);
            IncludeMovedAtoms(ring.AtomIds[0], moveSelection, wholeFragment: !moveSelection);
            return (moveSelection ? $"Kéo để di chuyển vùng chọn ({feedbackAtoms.Count} Atom)."
                : "Kéo bên trong vòng để di chuyển cả Molecule.", StandardCursorType.SizeAll);
        }
        return ("Kéo vùng trống để chọn nhiều đối tượng.", StandardCursorType.Arrow);
    }

    private void IncludeMovedAtoms(Guid anchor, bool moveSelection, bool wholeFragment = false)
    {
        if (Document is null) return;
        if (moveSelection) feedbackAtoms.UnionWith(SelectedAtomIds);
        if (wholeFragment) feedbackAtoms.UnionWith(MolecularGraph.ConnectedAtoms(Document, anchor));
        var molecule = Document.Molecules.FirstOrDefault(molecule => molecule.ContainsAtom(anchor));
        if (molecule is not null) feedbackAtoms.UnionWith(molecule.CoupledAtoms(anchor));
    }

    private string DefaultInteractionHint() => Tool switch
    {
        CanvasTool.Select => "Kéo cạnh hoặc bên trong vòng để di chuyển Molecule. Kéo Atom để chỉnh riêng.",
        CanvasTool.Atom => $"Nhấp để thêm hoặc thay bằng {PlacementElement.Symbol}. Giữ Shift để thay tiếp.",
        CanvasTool.Bond => PendingBondStartAtomId.HasValue ? "Chọn Atom thứ hai, hoặc kéo ra vùng trống để nối thêm."
            : "Nhấp hai Atom, hoặc kéo để vẽ Bond. Giữ Shift để vẽ tiếp.",
        CanvasTool.Ring => "Nhấp để đặt hoặc ghép Ring. ←/→ để xoay. Giữ Shift để đặt tiếp.",
        CanvasTool.Reaction => "Kéo để vẽ mũi tên, hoặc nhấp để thêm chữ / +. Giữ Shift để đặt tiếp.",
        CanvasTool.Group => "Nhấp Atom để gắn Group, hoặc nhấp vùng trống để đặt Group mới.",
        CanvasTool.Projection => "Nhấp để đặt hình chiếu. Giữ Shift để đặt tiếp.",
        _ => ""
    };

    private void RenderInteractionFeedback(DrawingContext context)
    {
        if (Document is null) return;
        if (feedbackAtoms.Count == 0 && feedbackBond is null && feedbackDiagram is null
            && SelectedAtomIds.Count == 0 && SelectedAtomId is null && SelectedBondId is null && PendingBondStartAtomId is null) return;
        var selected = SelectedAtomIds.ToHashSet();
        if (SelectedAtomId is Guid atomId) selected.Add(atomId);
        var pen = new Pen(FeedbackBrush, 1.25 / Zoom);
        using (context.PushOpacity(.85))
        {
            feedbackRenderer.DrawAtoms(context, Document, selected, GetRenderedPosition, pen, Zoom);
            if (selected.Count == 0)
                feedbackRenderer.DrawBond(context, Document, SelectedBondId, GetRenderedPosition, pen, Zoom);
            if (PendingBondStartAtomId is Guid pending && !selected.Contains(pending))
                feedbackRenderer.DrawAtoms(context, Document, new HashSet<Guid> { pending }, GetRenderedPosition, pen, Zoom);
        }
        using (context.PushOpacity(.45))
        {
            if (!feedbackAtoms.SetEquals(selected) && !(feedbackAtoms.Count == 1 && feedbackAtoms.Contains(PendingBondStartAtomId ?? Guid.Empty)))
                feedbackRenderer.DrawAtoms(context, Document, feedbackAtoms, GetRenderedPosition, pen, Zoom);
            if (feedbackAtoms.Count == 0 && feedbackBond != SelectedBondId)
                feedbackRenderer.DrawBond(context, Document, feedbackBond, GetRenderedPosition, pen, Zoom);
            if (feedbackDiagram != SelectedDiagramItemId && Document.DiagramItems.FirstOrDefault(item => item.Id == feedbackDiagram) is { } diagram)
                CanvasFeedbackRenderer.DrawFrame(context, DiagramRenderer.Bounds(diagram, Document, Appearance), pen, Zoom);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        pointerModifiers = e.KeyModifiers;
        RefreshInteractionFeedback();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        pointerModifiers = e.KeyModifiers;
        RefreshInteractionFeedback();
    }
}
