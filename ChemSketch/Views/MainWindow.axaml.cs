using System.Linq;
using ChemSketch.ViewModels;
using System;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ChemSketch.Application.Persistence;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;
using ChemSketch.Infrastructure.Persistence;
using ChemSketch.Views;

namespace ChemSketch.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel viewModel;
    private bool isUpdatingBondOrderPicker;
    private bool isUpdatingRingSizePicker;
    private bool isUpdatingCarbonLabelCheckBox;
    private bool isFileOperationInProgress;
    private Flyout ElementPickerFlyout => (Flyout)OtherElementsButton.Flyout!;

    public MainWindow()
    {
        InitializeComponent();
        var serializer = new JsonDocumentSerializer();
        var fileStore = new LocalDocumentFileStore();
        viewModel = new MainWindowViewModel(
            new SaveDocumentService(serializer, fileStore),
            new OpenDocumentService(serializer, fileStore));
        BondOrderPicker.SelectionChanged += HandleBondOrderSelectionChanged;
        RingSizePicker.SelectionChanged += HandleRingSizeSelectionChanged;
        ShowCarbonLabelCheckBox.IsCheckedChanged += HandleCarbonLabelVisibilityChanged;
        Canvas.AtomPlacementRequested += HandleAtomPlacementRequested;
        Canvas.AtomReplacementRequested += HandleAtomReplacementRequested;
        Canvas.RingPlacementRequested += HandleRingPlacementRequested;
        Canvas.AtomSelectionRequested += HandleAtomSelectionRequested;
        Canvas.BondSelectionRequested += HandleBondSelectionRequested;
        Canvas.BondAtomSelectionRequested += HandleBondAtomSelectionRequested;
        Canvas.AtomMoveRequested += HandleAtomMoveRequested;
        Canvas.ZoomChanged += HandleZoomChanged;
        AddHandler(KeyDownEvent, HandleEditorKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, HandleEditorKeyUp, RoutingStrategies.Tunnel);
        Deactivated += HandleEditorDeactivated;
        InitializeEditing();
        InitializeNotation();
        InitializeTemplates();
        InitializeChemistryHelp();
        InitializeInterface();
        InitializeRecovery();
        UpdateView();
    }

    private void HandleZoomChanged(object? sender, EventArgs args)
    {
        UpdateZoomLabel();
    }

    private void ResetZoomClick(object? sender, RoutedEventArgs args)
    {
        Canvas.ResetZoom();
    }

    private void UpdateZoomLabel()
    {
        ZoomLabel.Text = $"{Canvas.Zoom:P0}";
    }

    private void SelectElementClick(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { Tag: string symbol })
        {
            var element = ElementCatalog.Find(symbol);
            if (element is null)
            {
                return;
            }

            viewModel.SelectElement(element.Value);
            ElementPickerFlyout.Hide();
            UpdateView();
            Canvas.Focus();
        }
    }

    private void SelectSelectionToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectSelectionTool();
        UpdateView();
    }

    private void SelectAtomToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectAtomTool();
        UpdateView();
    }

    private void SelectBondToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectBondTool();
        UpdateView();
    }

    private void SelectRingToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectRingTool();
        UpdateView();
    }

    private void HandleRingSizeSelectionChanged(object? sender, SelectionChangedEventArgs args)
    {
        if (isUpdatingRingSizePicker)
        {
            return;
        }

        if (RingSizePicker.SelectedItem is ComboBoxItem { Tag: string size }
            && int.TryParse(size, out var ringSize))
        {
            viewModel.SelectRingSize(ringSize);
            UpdateView();
        }
    }

    private void HandleBondOrderSelectionChanged(object? sender, SelectionChangedEventArgs args)
    {
        if (isUpdatingBondOrderPicker)
        {
            return;
        }

        if (BondOrderPicker.SelectedItem is ComboBoxItem { Tag: string order })
        {
            viewModel.SelectBondOrder(order switch
            {
                "Double" => BondOrder.Double,
                "Triple" => BondOrder.Triple,
                "Aromatic" => BondOrder.Aromatic,
                _ => BondOrder.Single
            });
            UpdateView();
        }
    }

    private void HandleCarbonLabelVisibilityChanged(object? sender, RoutedEventArgs args)
    {
        if (isUpdatingCarbonLabelCheckBox)
        {
            return;
        }

        viewModel.SetSelectedCarbonLabelVisibility(ShowCarbonLabelCheckBox.IsChecked == true);
        UpdateView();
    }

    private void HandleAtomPlacementRequested(object? sender, Domain.Geometry.Point2D position)
    {
        viewModel.PlaceAtom(position);
        UpdateView();
    }

    private void HandleRingPlacementRequested(object? sender, RingPlacement placement)
    {
        viewModel.PlaceRing(placement);
        UpdateView();
    }

    private void HandleAtomReplacementRequested(object? sender, (Guid AtomId, bool KeepTool) request)
    {
        viewModel.ReplaceAtomElement(request.AtomId, request.KeepTool);
        UpdateView();
    }

    private void HandleAtomSelectionRequested(object? sender, Guid? atomId)
    {
        viewModel.SelectAtom(atomId);
        UpdateView();
    }

    private void HandleBondAtomSelectionRequested(object? sender, (Guid AtomId, bool KeepTool) request)
    {
        viewModel.SelectAtomForBond(request.AtomId, request.KeepTool);
        UpdateView();
    }

    private void HandleBondSelectionRequested(object? sender, Guid? bondId)
    {
        viewModel.SelectBond(bondId);
        UpdateView();
    }

    private void HandleAtomMoveRequested(object? sender, (Guid AtomId, Domain.Geometry.Point2D Position) move)
    {
        viewModel.MoveAtom(move.AtomId, move.Position);
        UpdateView();
    }

    private void DeleteClick(object? sender, RoutedEventArgs args)
    {
        viewModel.DeleteSelection();
        UpdateView();
    }

    private void UndoClick(object? sender, RoutedEventArgs args)
    {
        viewModel.Undo();
        UpdateView();
    }

    private void RedoClick(object? sender, RoutedEventArgs args)
    {
        viewModel.Redo();
        UpdateView();
    }

    private void HandleEditorKeyUp(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Space && Canvas.IsPanMode)
        {
            Canvas.EndPanMode();
            args.Handled = true;
        }
    }

    private void HandleEditorDeactivated(object? sender, EventArgs args)
    {
        Canvas.EndPanMode();
    }

    private async void HandleEditorKeyDown(object? sender, KeyEventArgs args)
    {
        var menu = new[] { FileMenuButton, LayoutMenuButton }.FirstOrDefault(button => button.Flyout?.IsOpen == true);
        if (menu is not null)
        {
            if (args.Key == Key.Escape) { menu.Flyout?.Hide(); args.Handled = true; }
            return;
        }
        if (RingLibraryFlyout.IsOpen)
        {
            if (args.Key == Key.Escape)
            {
                RingLibraryFlyout.Hide();
                Canvas.Focus();
                args.Handled = true;
            }
            return;
        }

        if (GroupLibraryFlyout.IsOpen)
        {
            if (args.Key == Key.Escape)
            {
                GroupLibraryFlyout.Hide();
                Canvas.Focus();
                args.Handled = true;
            }
            return;
        }

        if (await HandleFileShortcutAsync(args))
            return;

        if (args.Source is TextBox)
        {
            return;
        }

        if (args.Key == Key.Escape)
        {
            if (StructureToolsButton.Flyout?.IsOpen == true)
            {
                StructureToolsButton.Flyout.Hide();
                args.Handled = true;
                return;
            }
            if (ElementPickerFlyout.IsOpen)
            {
                ElementPickerFlyout.Hide();
                args.Handled = true;
                return;
            }

            Canvas.CancelInteraction();
            viewModel.SelectSelectionTool();
            args.Handled = true;
            UpdateView();
            return;
        }

        if (ElementPickerFlyout.IsOpen || StructureToolsButton.Flyout?.IsOpen == true)
        {
            return;
        }

        if (args.KeyModifiers == KeyModifiers.None && args.Source is not ComboBox
            && args.Source is not ComboBoxItem && HandleToolShortcut(args.Key))
        {
            args.Handled = true;
            UpdateView();
            return;
        }

        if (args.Key == Key.Space && args.KeyModifiers == KeyModifiers.None)
        {
            if (args.Source is Button or ComboBox or ComboBoxItem)
            {
                return;
            }

            Canvas.BeginPanMode();
            args.Handled = true;
            return;
        }

        var modifier = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;


        if (args.Key == Key.Home && args.KeyModifiers == KeyModifiers.None && args.Source is not ComboBox && args.Source is not ComboBoxItem && args.Source is not NumericUpDown)
        {
            Canvas.FitToDrawing();
            args.Handled = true;
            return;
        }





        if (args.Key == Key.C && args.KeyModifiers == modifier)
        {
            viewModel.CopySelection();
        }
        else if (args.Key == Key.V && args.KeyModifiers == modifier)
        {
            viewModel.PasteSelection();
        }
        else if (args.Key == Key.Z && args.KeyModifiers == modifier)
        {
            viewModel.Undo();
        }
        else if ((args.Key == Key.Z && args.KeyModifiers == (modifier | KeyModifiers.Shift))
            || (!OperatingSystem.IsMacOS() && args.Key == Key.Y && args.KeyModifiers == modifier))
        {
            viewModel.Redo();
        }
        else if ((args.Key == Key.Delete || args.Key == Key.Back)
            && args.KeyModifiers == KeyModifiers.None
            && viewModel.SelectedTool == CanvasTool.Select
            && viewModel.CanDeleteSelection)
        {
            viewModel.DeleteSelection();
        }
        else
        {
            return;
        }

        args.Handled = true;
        UpdateView();
    }

    private bool HandleToolShortcut(Key key)
    {
        switch (key)
        {
            case Key.V:
                viewModel.SelectSelectionTool();
                return true;
            case Key.A:
                viewModel.SelectAtomTool();
                return true;
            case Key.B:
                viewModel.SelectBondTool();
                return true;
            case Key.R:
                viewModel.SelectRingTool();
                return true;
            case Key.T:
                viewModel.SelectReactionTool();
                return true;
            case Key.Left when viewModel.SelectedTool is CanvasTool.Ring or CanvasTool.Projection:
                viewModel.RotateRing(-30);
                return true;
            case Key.Right when viewModel.SelectedTool is CanvasTool.Ring or CanvasTool.Projection:
                viewModel.RotateRing(30);
                return true;
            case Key.C:
                viewModel.SelectElement(Element.Carbon);
                return true;
            case Key.O:
                viewModel.SelectElement(Element.Oxygen);
                return true;
            case Key.N:
                viewModel.SelectElement(Element.Nitrogen);
                return true;
        }

        var number = key switch
        {
            Key.D1 or Key.NumPad1 => 1,
            Key.D2 or Key.NumPad2 => 2,
            Key.D3 or Key.NumPad3 => 3,
            Key.D4 or Key.NumPad4 => 4,
            Key.D5 or Key.NumPad5 => 5,
            Key.D6 or Key.NumPad6 => 6,
            Key.D7 or Key.NumPad7 => 7,
            Key.D8 or Key.NumPad8 => 8,
            _ => 0
        };
        if (viewModel.SelectedTool == CanvasTool.Ring && number is >= 3 and <= 8)
        {
            viewModel.SelectRingSize(number);
            return true;
        }

        if (viewModel.SelectedTool != CanvasTool.Ring && number is >= 1 and <= 3)
        {
            viewModel.SelectBondOrder((BondOrder)number);
            return true;
        }

        return false;
    }

    private void UpdateView()
    {
        UpdateZoomLabel();
        Canvas.Document = viewModel.Session.Document;
        Canvas.Tool = viewModel.SelectedTool;
        Canvas.RingSize = viewModel.SelectedRingSize;
        Canvas.SelectedAtomId = viewModel.SelectedAtomId;
        Canvas.SelectedBondId = viewModel.SelectedBondId;
        Canvas.PendingBondStartAtomId = viewModel.PendingBondStartAtomId;
        Canvas.InvalidateVisual();
        UndoButton.IsEnabled = viewModel.CanUndo;
        RedoButton.IsEnabled = viewModel.CanRedo;
        DeleteButton.IsEnabled = viewModel.CanDeleteSelection;
        SelectToolButton.IsChecked = viewModel.SelectedTool == CanvasTool.Select;
        AtomToolButton.IsChecked = viewModel.SelectedTool == CanvasTool.Atom;
        BondToolButton.IsChecked = viewModel.SelectedTool == CanvasTool.Bond;
        RingToolButton.IsChecked = viewModel.SelectedTool == CanvasTool.Ring;
        AtomToolButton.Content = viewModel.SelectedElement.Symbol;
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

        var isFileOperationBusy = isFileOperationInProgress || viewModel.IsSaving || viewModel.IsOpening;
        SaveButton.IsEnabled = !isFileOperationBusy;
        SaveButton.Classes.Set("primary", viewModel.Session.IsDirty);
        SaveButton.Classes.Set("outlined", !viewModel.Session.IsDirty);
        DocumentTitleLabel.Classes.Set("unsaved", viewModel.Session.IsDirty);
        OpenButton.IsEnabled = !isFileOperationBusy;
        var unsavedMarker = viewModel.Session.IsDirty ? " *" : string.Empty;
        var displayTitle = viewModel.CurrentFilePath is null ? viewModel.Session.Document.Title : System.IO.Path.GetFileName(viewModel.CurrentFilePath);
        Title = $"{displayTitle}{unsavedMarker} - ChemSketch";
        DocumentTitleLabel.Text = $"{displayTitle}{unsavedMarker}";
        ToolTip.SetTip(DocumentTitleLabel, viewModel.CurrentFilePath ?? viewModel.Session.Document.Title);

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

        var tool = viewModel.SelectedTool switch
        {
            CanvasTool.Select => viewModel.SelectedBondId is not null
                ? $"Chỉnh sửa | Bond ({viewModel.SelectedBondOrder})"
                : "Chỉnh sửa",
            CanvasTool.Bond => $"Bond ({viewModel.SelectedBondOrder})",
            CanvasTool.Ring => $"{ringInfo.Name} ({ringInfo.AtomCount ?? viewModel.SelectedRingSize} Atom)",
            CanvasTool.Reaction => "Sơ đồ",
            _ => viewModel.SelectedElement.Symbol
        };
        StatusLabel.Text = $"{tool} | {viewModel.AtomCount} Atom | {viewModel.BondCount} Bond";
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
        if (viewModel.StatusMessage is not null)
        {
            StatusLabel.Text += $" | {viewModel.StatusMessage}";
        }
    }
}
