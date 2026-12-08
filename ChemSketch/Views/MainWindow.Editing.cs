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

    private void InitializeEditing()
    {
        DiagramEditorPanel.Applied += (_, _) => Canvas.Focus();
        ChemistryHelp.Attach((Control)ReactionKindPicker.Items[4]!, MechanismHelp.For(DiagramItemKind.ElectronPairArrow));
        ChemistryHelp.Attach((Control)ReactionKindPicker.Items[5]!, MechanismHelp.For(DiagramItemKind.SingleElectronArrow));
        Canvas.FragmentSelectionRequested += (_, id) => { viewModel.SelectFragment(id); };
        Canvas.FragmentMoveRequested += (_, delta) => { viewModel.MoveFragment(delta); };
        Canvas.BondExtensionRequested += (_, request) =>
        {
            viewModel.ExtendBond(request.StartId, request.EndId, request.Start, request.End, request.KeepTool);
        };
        Canvas.DiagramPlacementRequested += (_, request) => { viewModel.PlaceDiagramItem(request.Item, request.KeepTool); };
        Canvas.DiagramSelectionRequested += (_, id) => { viewModel.SelectDiagramItem(id); };
        Canvas.DiagramEditRequested += (_, item) => { viewModel.EditDiagramItem(item); };
        MechanismSnapInput.IsCheckedChanged += (_, _) => Canvas.SnapMechanismAnchors = MechanismSnapInput.IsChecked == true;
        BondStylePicker.SelectionChanged += (_, _) =>
        {
            if (isUpdatingEditingControls || BondStylePicker.SelectedIndex < 0)
                return;
            viewModel.SelectBondStyle((BondStyle)BondStylePicker.SelectedIndex);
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
        };
    }

    private void SelectReactionToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectReactionTool();
    }
    private void RotateRingClick(object? sender, RoutedEventArgs args)
    {
        viewModel.RotateRing();
    }
    private void ReverseStereoClick(object? sender, RoutedEventArgs args)
    {
        viewModel.ReverseSelectedStereo();
    }
    private void RotateSelectionClick(object? sender, RoutedEventArgs args)
    {
        var degrees = (double)(MoleculeRotationInput.Value ?? 15);
        var direction = sender is Button { Tag: "-1" } ? -1 : 1;
        Canvas.CancelInteraction();
        viewModel.RotateSelection(direction * degrees);

        Canvas.Focus();
    }
    private void SelectMoleculeClick(object? sender, RoutedEventArgs args)
    {
        if (viewModel.SelectedAtomId is Guid id)
            viewModel.SelectFragment(id);
    }
    private void CopyMoleculeClick(object? sender, RoutedEventArgs args)
    {
        viewModel.CopySelection();
    }
    private void PasteMoleculeClick(object? sender, RoutedEventArgs args)
    {
        viewModel.PasteSelection();
    }
    private void CloseInspectorClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectSelectionTool();
    }
    private void UpdateEditingView()
    {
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
        DiagramEditorPanel.Refresh(viewModel);
        var mechanism = item?.IsElectronFlow == true;
        var currentKind = item?.Kind ?? viewModel.SelectedDiagramKind;
        if (currentKind is DiagramItemKind.ElectronPairArrow or DiagramItemKind.SingleElectronArrow)
            ChemistryHelp.Attach(ReactionKindPicker, MechanismHelp.For(currentKind));
        else ToolTip.SetTip(ReactionKindPicker, "Chọn mũi tên phản ứng, cơ chế hoặc chú thích.");
        MechanismSnapInput.IsVisible = mechanism || viewModel.SelectedTool == CanvasTool.Reaction
            && viewModel.SelectedDiagramKind is DiagramItemKind.ElectronPairArrow or DiagramItemKind.SingleElectronArrow;
        if (item is not null)
            ToolHintLabel.Text = item.IsElectronFlow ? "Kéo hình thoi để uốn, kéo đầu mút để bám Atom/Bond. Kéo thân để di chuyển tự do."
                : item.Kind is DiagramItemKind.Arrow or DiagramItemKind.EquilibriumArrow
                ? "Kéo thân để di chuyển, kéo đầu mút để đổi kích thước. Sửa nhãn trong bảng thuộc tính."
                : "Kéo để di chuyển. Chọn văn bản để sửa; nhấn Delete để xóa.";
        else if (viewModel.SelectedTool == CanvasTool.Reaction && MechanismSnapInput.IsVisible)
            ToolHintLabel.Text = "Kéo từ nguồn electron đến nơi nhận. Vòng xanh báo điểm bám; giữ Shift để vẽ tiếp.";
        else if (viewModel.SelectedAtomIds.Count > 1)
            ToolHintLabel.Text = "Kéo Atom, Bond hoặc trong vòng để di chuyển phần đã chọn. Ctrl/Cmd+C để sao chép; Ctrl/Cmd+V để dán.";

    }
}
