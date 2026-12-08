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
using ChemSketch.Application.Lessons;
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
    private Flyout ElementPickerFlyout => (Flyout)OtherElementsButton.Flyout!;

    // XAML loader/designer cần constructor rỗng; App truyền dịch vụ vào constructor bên dưới.
    public MainWindow() : this(new DesktopServices()) { }

    private MainWindow(DesktopServices services) : this(services.CreateEditor(), services.CreateLibrary(), services.Serializer)
    {
        Closed += (_, _) => services.Dispose();
    }

    public MainWindow(MainWindowViewModel viewModel, ILessonLibrary library, IDocumentSerializer serializer)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        lessonLibrary = library;
        documentSerializer = serializer;
        InitializePresentation();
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
        RefreshEditorVisuals();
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

            Canvas.Focus();
        }
    }

    private void SelectSelectionToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectSelectionTool();
    }

    private void SelectAtomToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectAtomTool();
    }

    private void SelectBondToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectBondTool();
    }

    private void SelectRingToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectRingTool();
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
        }
    }

    private void HandleCarbonLabelVisibilityChanged(object? sender, RoutedEventArgs args)
    {
        if (isUpdatingCarbonLabelCheckBox)
        {
            return;
        }

        viewModel.SetSelectedCarbonLabelVisibility(ShowCarbonLabelCheckBox.IsChecked == true);
    }

    private void HandleAtomPlacementRequested(object? sender, Domain.Geometry.Point2D position)
    {
        viewModel.PlaceAtom(position);
    }

    private void HandleRingPlacementRequested(object? sender, RingPlacement placement)
    {
        viewModel.PlaceRing(placement);
    }

    private void HandleAtomReplacementRequested(object? sender, (Guid AtomId, bool KeepTool) request)
    {
        viewModel.ReplaceAtomElement(request.AtomId, request.KeepTool);
    }

    private void HandleAtomSelectionRequested(object? sender, Guid? atomId)
    {
        viewModel.SelectAtom(atomId);
    }

    private void HandleBondAtomSelectionRequested(object? sender, (Guid AtomId, bool KeepTool) request)
    {
        viewModel.SelectAtomForBond(request.AtomId, request.KeepTool);
    }

    private void HandleBondSelectionRequested(object? sender, Guid? bondId)
    {
        viewModel.SelectBond(bondId);
    }

    private void HandleAtomMoveRequested(object? sender, (Guid AtomId, Domain.Geometry.Point2D Position) move)
    {
        viewModel.MoveAtom(move.AtomId, move.Position);
    }

    private void DeleteClick(object? sender, RoutedEventArgs args)
    {
        viewModel.DeleteSelection();
    }

    private void UndoClick(object? sender, RoutedEventArgs args)
    {
        viewModel.Undo();
    }

    private void RedoClick(object? sender, RoutedEventArgs args)
    {
        viewModel.Redo();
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

}
