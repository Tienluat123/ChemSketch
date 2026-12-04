using ChemSketch.ViewModels;
using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Input;
using ChemSketch.Controls.Help;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private bool isUpdatingEditingControls;
    private Guid? editorItemId;

    private void InitializeEditing()
    {
        ChemistryHelp.Attach((Control)ReactionKindPicker.Items[4]!, MechanismHelp.For(DiagramItemKind.ElectronPairArrow));
        ChemistryHelp.Attach((Control)ReactionKindPicker.Items[5]!, MechanismHelp.For(DiagramItemKind.SingleElectronArrow));
        Canvas.FragmentSelectionRequested += (_, id) => { viewModel.SelectFragment(id); UpdateView(); };
        Canvas.FragmentMoveRequested += (_, delta) => { viewModel.MoveFragment(delta); UpdateView(); };
        Canvas.BondExtensionRequested += (_, request) =>
        {
            viewModel.ExtendBond(request.StartId, request.EndId, request.Start, request.End, request.KeepTool);
            UpdateView();
        };
        Canvas.DiagramPlacementRequested += (_, request) => { viewModel.PlaceDiagramItem(request.Item, request.KeepTool); UpdateView(); };
        Canvas.DiagramSelectionRequested += (_, id) => { viewModel.SelectDiagramItem(id); UpdateView(); };
        Canvas.DiagramEditRequested += (_, item) => { viewModel.EditDiagramItem(item); UpdateView(); };
        MechanismSnapInput.IsCheckedChanged += (_, _) => Canvas.SnapMechanismAnchors = MechanismSnapInput.IsChecked == true;
        BondStylePicker.SelectionChanged += (_, _) =>
        {
            if (isUpdatingEditingControls || BondStylePicker.SelectedIndex < 0)
                return;
            viewModel.SelectBondStyle((BondStyle)BondStylePicker.SelectedIndex);
            UpdateView();
        };
        ReactionKindPicker.SelectionChanged += (_, _) =>
        {
            if (isUpdatingEditingControls || ReactionKindPicker.SelectedIndex < 0)
                return;
            var kind = (DiagramItemKind)ReactionKindPicker.SelectedIndex;
            if (viewModel.SelectedDiagramItem is { } selected
                && selected.Kind is not (DiagramItemKind.Text or DiagramItemKind.Plus)
                && kind is not (DiagramItemKind.Text or DiagramItemKind.Plus))
            {
                var edited = selected.DeepClone();
                edited.Kind = kind;
                if (!edited.IsElectronFlow) edited.StartAnchor = edited.EndAnchor = null;
                else if (!selected.IsElectronFlow) edited.Bend = .35;
                viewModel.EditDiagramItem(edited);
            }
            else
                viewModel.SelectReactionTool(kind);
            UpdateView();
        };
    }

    private void SelectReactionToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectReactionTool();
        UpdateView();
    }
    private void RotateRingClick(object? sender, RoutedEventArgs args)
    {
        viewModel.RotateRing();
        UpdateView();
    }
    private void ReverseStereoClick(object? sender, RoutedEventArgs args)
    {
        viewModel.ReverseSelectedStereo();
        UpdateView();
    }
    private void RotateSelectionClick(object? sender, RoutedEventArgs args)
    {
        var degrees = (double)(MoleculeRotationInput.Value ?? 15);
        var direction = sender is Button { Tag: "-1" } ? -1 : 1;
        Canvas.CancelInteraction();
        viewModel.RotateSelection(direction * degrees);
        UpdateView();
        Canvas.Focus();
    }
    private void SelectMoleculeClick(object? sender, RoutedEventArgs args)
    {
        if (viewModel.SelectedAtomId is Guid id)
            viewModel.SelectFragment(id);
        UpdateView();
    }
    private void CopyMoleculeClick(object? sender, RoutedEventArgs args)
    {
        viewModel.CopySelection();
        UpdateView();
    }
    private void PasteMoleculeClick(object? sender, RoutedEventArgs args)
    {
        viewModel.PasteSelection();
        UpdateView();
    }
    private void CloseInspectorClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectSelectionTool();
        UpdateView();
    }
    private void ApplyDiagramClick(object? sender, RoutedEventArgs args)
    {
        if (viewModel.SelectedDiagramItem is not { } selected)
            return;
        var edited = selected.DeepClone();
        if (selected.IsElectronFlow)
            edited.Bend = (double)(MechanismBendInput.Value ?? .35m);
        edited.Text = DiagramTextInput.Text ?? "";
        edited.AboveText = DiagramAboveInput.Text ?? "";
        edited.BelowText = DiagramBelowInput.Text ?? "";
        viewModel.EditDiagramItem(edited);
        UpdateView();
        Canvas.Focus();
    }

    private void FlipMechanismClick(object? sender, RoutedEventArgs args)
    {
        if (viewModel.SelectedDiagramItem is not { IsElectronFlow: true } item) return;
        var edited = item.DeepClone();
        edited.Bend = -(double)(MechanismBendInput.Value ?? (decimal)item.Bend);
        viewModel.EditDiagramItem(edited);
        UpdateView();
    }

    private void DetachMechanismClick(object? sender, RoutedEventArgs args)
    {
        if (viewModel.SelectedDiagramItem is not { IsElectronFlow: true } item) return;
        var edited = ChemSketch.Domain.Geometry.MechanismGeometry.Resolve(viewModel.Session.Document, item);
        edited.StartAnchor = edited.EndAnchor = null;
        viewModel.EditDiagramItem(edited);
        UpdateView();
    }

    private void UpdateEditingView()
    {
        Canvas.SelectedAtomIds = viewModel.SelectedAtomIds;
        Canvas.SelectedDiagramItemId = viewModel.SelectedDiagramItemId;
        Canvas.RingTemplate = viewModel.SelectedRingTemplate;
        Canvas.RingRotation = viewModel.RingRotation;
        Canvas.BondStyle = viewModel.SelectedBondStyle;
        Canvas.BondOrder = viewModel.SelectedBondOrder;
        Canvas.ReactionKind = viewModel.SelectedDiagramKind;
        Canvas.SnapMechanismAnchors = MechanismSnapInput.IsChecked == true;
        ReactionToolButton.IsChecked = viewModel.SelectedTool == CanvasTool.Reaction;
        FragmentOptionsPanel.IsVisible = viewModel.SelectedTool == CanvasTool.Select && viewModel.SelectedDiagramItemId is null
            && (viewModel.CanCopy || viewModel.CanPaste && viewModel.SelectedBondId is null);
        SelectMoleculeButton.IsEnabled = viewModel.CanCopy;
        CopyMoleculeButton.IsEnabled = viewModel.CanCopy;
        PasteMoleculeButton.IsEnabled = viewModel.CanPaste;
        RotationOptionsPanel.IsVisible = viewModel.CanRotateSelection;
        ReverseStereoButton.IsVisible = viewModel.CanReverseStereo;
        ReactionOptionsPanel.IsVisible = viewModel.SelectedTool == CanvasTool.Reaction || viewModel.SelectedDiagramItemId is not null;
        RingSizePicker.IsEnabled = viewModel.SelectedRingTemplate == RingTemplate.Polygon;
        isUpdatingEditingControls = true;
        try
        {
            BondStylePicker.SelectedIndex = (int)viewModel.SelectedBondStyle;
            UpdateRingLibraryView();
            ReactionKindPicker.SelectedIndex = (int)(viewModel.SelectedDiagramItem?.Kind ?? viewModel.SelectedDiagramKind);
        }
        finally { isUpdatingEditingControls = false; }
        var item = viewModel.SelectedDiagramItem;
        DiagramEditorPanel.IsVisible = item is not null && item.Kind != DiagramItemKind.Plus;
        DiagramArrowFields.IsVisible = item?.Kind is DiagramItemKind.Arrow or DiagramItemKind.EquilibriumArrow;
        DiagramTextFields.IsVisible = item?.Kind == DiagramItemKind.Text;
        var mechanism = item?.IsElectronFlow == true;
        var currentKind = item?.Kind ?? viewModel.SelectedDiagramKind;
        if (currentKind is DiagramItemKind.ElectronPairArrow or DiagramItemKind.SingleElectronArrow)
            ChemistryHelp.Attach(ReactionKindPicker, MechanismHelp.For(currentKind));
        else ToolTip.SetTip(ReactionKindPicker, "Chọn mũi tên phản ứng, cơ chế hoặc chú thích.");
        MechanismFields.IsVisible = mechanism;
        MechanismSnapInput.IsVisible = mechanism || viewModel.SelectedTool == CanvasTool.Reaction
            && viewModel.SelectedDiagramKind is DiagramItemKind.ElectronPairArrow or DiagramItemKind.SingleElectronArrow;
        if (item is not null && mechanism)
        {
            MechanismBendInput.Value = (decimal)item.Bend;
            MechanismDescriptionLabel.Text = item.Kind == DiagramItemKind.ElectronPairArrow
                ? "Đầu đầy biểu diễn chuyển một cặp electron (2e⁻)." : "Đầu móc fishhook biểu diễn chuyển một electron (1e⁻).";
            string Link(DiagramAnchor? anchor) => anchor is null ? "tự do" : anchor.Kind == DiagramAnchorKind.Atom ? "Atom" : "Bond";
            MechanismAttachmentLabel.Text = $"Điểm đầu: {Link(item.StartAnchor)} · Điểm cuối: {Link(item.EndAnchor)}";
            DetachMechanismButton.IsEnabled = item.StartAnchor is not null || item.EndAnchor is not null;
        }
        if (item is not null)
            ToolHintLabel.Text = item.IsElectronFlow ? "Kéo hình thoi để uốn, kéo đầu mút để bám Atom/Bond. Kéo thân để di chuyển tự do."
                : item.Kind is DiagramItemKind.Arrow or DiagramItemKind.EquilibriumArrow
                ? "Kéo thân để di chuyển, kéo đầu mút để đổi kích thước. Sửa nhãn trong bảng thuộc tính."
                : "Kéo để di chuyển. Chọn văn bản để sửa; nhấn Delete để xóa.";
        else if (viewModel.SelectedTool == CanvasTool.Reaction && MechanismSnapInput.IsVisible)
            ToolHintLabel.Text = "Kéo từ nguồn electron đến nơi nhận. Vòng xanh báo điểm bám; giữ Shift để vẽ tiếp.";
        else if (viewModel.SelectedAtomIds.Count > 1)
            ToolHintLabel.Text = "Kéo Atom, Bond hoặc trong vòng để di chuyển phần đã chọn. Ctrl/Cmd+C để sao chép; Ctrl/Cmd+V để dán.";
        if (editorItemId != item?.Id)
        {
            editorItemId = item?.Id;
            DiagramTextInput.Text = item?.Text ?? "";
            DiagramAboveInput.Text = item?.AboveText ?? "";
            DiagramBelowInput.Text = item?.BelowText ?? "";
        }
    }
}
