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
        Canvas.InteractionHintChanged += CanvasInteractionHintChanged;
        viewModel.PropertyChanged += EditorStateChanged;
        Closed += (_, _) =>
        {
            editorClosed = true;
            Canvas.InteractionHintChanged -= CanvasInteractionHintChanged;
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

        UpdateCanvasHint();
        UpdateEditingView();
        UpdateNotationView();
        UpdateTemplatesView();
        UpdateInterfaceView();
        UpdateOriginView();
    }

    private void CanvasInteractionHintChanged(object? sender, EventArgs args) => UpdateCanvasHint();

    private void UpdateCanvasHint()
    {
        ToolHintLabel.Text = Canvas.InteractionHint;
        ToolTip.SetTip(ToolHintLabel, ToolHintLabel.Text);
    }

    private void DismissStatusClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        viewModel.DismissStatusMessage();
        Canvas.Focus();
    }
}
