using System;
using System.ComponentModel;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Input;
using ChemSketch.Domain.Geometry;
using ChemSketch.Presentation;
using Avalonia.Threading;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private bool visualRefreshPending;
    private bool editorClosed;
    private EditorCanvasPresenter? canvasPresenter;

    private void InitializePresentation()
    {
        DataContext = viewModel;
        canvasPresenter = new EditorCanvasPresenter(Canvas, viewModel);
        viewModel.PropertyChanged += EditorStateChanged;
        Closed += (_, _) =>
        {
            editorClosed = true;
            viewModel.PropertyChanged -= EditorStateChanged;
        };
    }

    private void EditorStateChanged(object? sender, PropertyChangedEventArgs args)
    {
        canvasPresenter?.Refresh();
        if (visualRefreshPending || editorClosed)
            return;

        visualRefreshPending = true;
        // Một thao tác đổi nhiều trường; chỉ đồng bộ canvas/inspector khi thao tác đã xong.
        Dispatcher.UIThread.Post(() =>
        {
            visualRefreshPending = false;
            if (!editorClosed)
                RefreshEditorVisuals();
        });
    }
    private void RefreshEditorVisuals()
    {
        UpdateZoomLabel();
        canvasPresenter?.Refresh();
        AutomationProperties.SetName(AtomToolButton, $"Atom: {viewModel.SelectedElement.Symbol}");
        ToolTip.SetTip(AtomToolButton, $"Thêm hoặc thay bằng {viewModel.SelectedElement.Symbol} (A)");
        CarbonElementButton.IsChecked = viewModel.ActiveElementSymbol == "C";
        OxygenElementButton.IsChecked = viewModel.ActiveElementSymbol == "O";
        NitrogenElementButton.IsChecked = viewModel.ActiveElementSymbol == "N";
        var isOtherElement = viewModel.ActiveElementSymbol is not ("C" or "N" or "O");
        OtherElementsButton.Classes.Set("selected", isOtherElement);
        OtherElementLabel.Text = isOtherElement ? viewModel.ActiveElementSymbol : "Khác";
        AutomationProperties.SetName(OtherElementsButton, $"Nguyên tố khác. Đang chọn: {viewModel.ActiveElementSymbol}");
        foreach (var control in OtherElementsPanel.Children)
        {
            if (control is ToggleButton button)
            {
                button.IsChecked = button.Tag is string symbol && symbol == viewModel.ActiveElementSymbol;
            }
        }

        ElementOptionsPanel.IsVisible = viewModel.SelectedTool == CanvasTool.Atom
            || (viewModel.SelectedTool == CanvasTool.Select && viewModel.SelectedBondId is null
                && viewModel.SelectedDiagramItemId is null && viewModel.SelectedAtomIds.Count <= 1);
        if (!ElementOptionsPanel.IsVisible)
        {
            ElementPickerFlyout.Hide();
        }

        BondOptionsPanel.IsVisible = viewModel.SelectedTool == CanvasTool.Bond || viewModel.SelectedBondId is not null;
        RingOptionsPanel.IsVisible = viewModel.SelectedTool == CanvasTool.Ring;
        isUpdatingCarbonLabelCheckBox = true;
        try
        {
            ShowCarbonLabelCheckBox.IsEnabled = viewModel.CanChangeCarbonLabel;
            ShowCarbonLabelCheckBox.IsChecked = viewModel.IsCarbonLabelShown;
            ShowCarbonLabelCheckBox.IsVisible = viewModel.CanChangeCarbonLabel || viewModel.IsCarbonLabelShown;
        }
        finally
        {
            isUpdatingCarbonLabelCheckBox = false;
        }

        var ringInfo = RingTemplateCatalog.Get(viewModel.SelectedRingTemplate);
        var ringSizeIndex = (ringInfo.AtomCount ?? viewModel.SelectedRingSize) - RingGeometry.MinimumSize;
        if (RingSizePicker.SelectedIndex != ringSizeIndex)
        {
            isUpdatingRingSizePicker = true;
            try
            {
                RingSizePicker.SelectedIndex = ringSizeIndex;
            }
            finally
            {
                isUpdatingRingSizePicker = false;
            }
        }

        var selectedIndex = viewModel.SelectedBondOrder switch
        {
            BondOrder.Single => 0,
            BondOrder.Double => 1,
            BondOrder.Triple => 2,
            BondOrder.Aromatic => 3,
            _ => -1
        };
        if (BondOrderPicker.SelectedIndex != selectedIndex)
        {
            isUpdatingBondOrderPicker = true;
            try
            {
                BondOrderPicker.SelectedIndex = selectedIndex;
            }
            finally
            {
                isUpdatingBondOrderPicker = false;
            }
        }

        ToolHintLabel.Text = viewModel.SelectedTool switch
        {
            CanvasTool.Select => "Kéo cạnh hoặc bên trong vòng để di chuyển Molecule. Kéo Atom để chỉnh riêng.",
            CanvasTool.Atom => $"Nhấp để thêm {viewModel.SelectedElement.Symbol} hoặc thay Atom. Giữ Shift để thay tiếp.",
            CanvasTool.Bond => "Nhấp hai Atom, hoặc kéo ra vùng trống để nối thêm. Giữ Shift để vẽ tiếp.",
            CanvasTool.Ring => "Nhấp để đặt hoặc ghép Ring. ←/→ để xoay. Giữ Shift để đặt tiếp.",
            CanvasTool.Reaction => "Kéo để vẽ mũi tên, hoặc nhấp để thêm chữ / +. Giữ Shift để đặt tiếp.",
            _ => string.Empty
        };
        UpdateEditingView();
        UpdateNotationView();
        UpdateTemplatesView();
        UpdateInterfaceView();
        UpdateOriginView();
        ToolTip.SetTip(ToolHintLabel, ToolHintLabel.Text);
    }
}
