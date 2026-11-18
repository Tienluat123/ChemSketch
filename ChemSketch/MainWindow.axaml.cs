using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ChemSketch.Application.Persistence;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Input;
using ChemSketch.Infrastructure.Persistence;
using ChemSketch.Views;

namespace ChemSketch;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel viewModel;
    private bool isUpdatingBondOrderPicker;
    private bool isFileOperationInProgress;

    public MainWindow()
    {
        InitializeComponent();
        var serializer = new JsonDocumentSerializer();
        var fileStore = new LocalDocumentFileStore();
        viewModel = new MainWindowViewModel(
            new SaveDocumentService(serializer, fileStore),
            new OpenDocumentService(serializer, fileStore));
        BondOrderPicker.SelectionChanged += HandleBondOrderSelectionChanged;
        Canvas.AtomPlacementRequested += HandleAtomPlacementRequested;
        Canvas.AtomSelectionRequested += HandleAtomSelectionRequested;
        Canvas.BondSelectionRequested += HandleBondSelectionRequested;
        Canvas.BondAtomSelectionRequested += HandleBondAtomSelectionRequested;
        Canvas.AtomMoveRequested += HandleAtomMoveRequested;
        Canvas.ZoomChanged += HandleZoomChanged;
        AddHandler(KeyDownEvent, HandleEditorKeyDown, RoutingStrategies.Tunnel);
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
            viewModel.SelectElement(symbol switch
            {
                "O" => Element.Oxygen,
                "N" => Element.Nitrogen,
                _ => Element.Carbon
            });
            UpdateView();
        }
    }

    private void SelectSelectionToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectSelectionTool();
        UpdateView();
    }

    private void SelectAtomToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectElement(viewModel.SelectedElement);
        UpdateView();
    }

    private void SelectBondToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectBondTool();
        UpdateView();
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
                _ => BondOrder.Single
            });
            UpdateView();
        }
    }

    private void HandleAtomPlacementRequested(object? sender, Domain.Geometry.Point2D position)
    {
        viewModel.PlaceAtom(position);
        UpdateView();
    }

    private void HandleAtomSelectionRequested(object? sender, Guid? atomId)
    {
        viewModel.SelectAtom(atomId);
        UpdateView();
    }

    private void HandleBondAtomSelectionRequested(object? sender, Guid atomId)
    {
        viewModel.SelectAtomForBond(atomId);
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

    private async void SaveClick(object? sender, RoutedEventArgs args)
    {
        await SaveDocumentAsync();
    }

    private async Task SaveDocumentAsync()
    {
        if (isFileOperationInProgress || viewModel.IsSaving || viewModel.IsOpening)
        {
            return;
        }

        isFileOperationInProgress = true;
        UpdateView();
        try
        {
            if (!StorageProvider.CanSave)
            {
                viewModel.ReportSaveFailure("The file picker is not available.");
                return;
            }

            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save ChemSketch document",
                SuggestedFileName = "Untitled molecule.json",
                DefaultExtension = "json",
                FileTypeChoices = [new FilePickerFileType("ChemSketch JSON") { Patterns = ["*.json"] }],
                ShowOverwritePrompt = true
            });
            if (file is null)
            {
                return;
            }

            var filePath = file.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(filePath))
            {
                viewModel.ReportSaveFailure("Choose a local file to save this document.");
                return;
            }

            await viewModel.SaveAsync(filePath);
        }
        catch (Exception exception)
        {
            viewModel.ReportSaveFailure(exception.Message);
        }
        finally
        {
            isFileOperationInProgress = false;
            UpdateView();
        }
    }

    private async void OpenClick(object? sender, RoutedEventArgs args)
    {
        await OpenDocumentAsync();
    }

    private async Task OpenDocumentAsync()
    {
        if (isFileOperationInProgress || viewModel.IsSaving || viewModel.IsOpening)
        {
            return;
        }

        isFileOperationInProgress = true;
        UpdateView();
        try
        {
            if (!StorageProvider.CanOpen)
            {
                viewModel.ReportOpenFailure("The file picker is not available.");
                return;
            }

            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open ChemSketch document",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("ChemSketch JSON") { Patterns = ["*.json"] }]
            });
            if (files.Count == 0)
            {
                return;
            }

            var filePath = files[0].TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(filePath))
            {
                viewModel.ReportOpenFailure("Choose a local file to open.");
                return;
            }

            var document = await viewModel.ReadDocumentAsync(filePath);
            if (document is null)
            {
                return;
            }

            if (viewModel.Session.IsDirty)
            {
                var confirmed = await new UnsavedChangesDialog().ShowDialog<bool>(this);
                if (!confirmed)
                {
                    return;
                }
            }

            viewModel.OpenDocument(document);
        }
        catch (Exception exception)
        {
            viewModel.ReportOpenFailure(exception.Message);
        }
        finally
        {
            isFileOperationInProgress = false;
            UpdateView();
        }
    }

    private async void HandleEditorKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Source is TextBox)
        {
            return;
        }

        var modifier = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
        if (args.Key == Key.S && args.KeyModifiers == modifier)
        {
            args.Handled = true;
            await SaveDocumentAsync();
            return;
        }

        if (args.Key == Key.O && args.KeyModifiers == modifier)
        {
            args.Handled = true;
            await OpenDocumentAsync();
            return;
        }

        if (args.Key == Key.Z && args.KeyModifiers == modifier)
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
            && (viewModel.SelectedAtomId is not null || viewModel.SelectedBondId is not null))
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

    private void UpdateView()
    {
        UpdateZoomLabel();
        Canvas.Document = viewModel.Session.Document;
        Canvas.Tool = viewModel.SelectedTool;
        Canvas.SelectedAtomId = viewModel.SelectedAtomId;
        Canvas.SelectedBondId = viewModel.SelectedBondId;
        Canvas.PendingBondStartAtomId = viewModel.PendingBondStartAtomId;
        Canvas.InvalidateVisual();
        UndoButton.IsEnabled = viewModel.CanUndo;
        RedoButton.IsEnabled = viewModel.CanRedo;
        var isFileOperationBusy = isFileOperationInProgress || viewModel.IsSaving || viewModel.IsOpening;
        SaveButton.IsEnabled = !isFileOperationBusy;
        OpenButton.IsEnabled = !isFileOperationBusy;
        var unsavedMarker = viewModel.Session.IsDirty ? " *" : string.Empty;
        Title = $"{viewModel.Session.Document.Title}{unsavedMarker} - ChemSketch";

        var selectedIndex = viewModel.SelectedBondOrder switch
        {
            BondOrder.Single => 0,
            BondOrder.Double => 1,
            BondOrder.Triple => 2,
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
                ? $"Select | Bond ({viewModel.SelectedBondOrder})"
                : "Select",
            CanvasTool.Bond => $"Bond ({viewModel.SelectedBondOrder})",
            _ => viewModel.SelectedElement.Symbol
        };
        StatusLabel.Text = $"{tool} | {viewModel.AtomCount} atoms | {viewModel.BondCount} bonds";
        if (viewModel.StatusMessage is not null)
        {
            StatusLabel.Text += $" | {viewModel.StatusMessage}";
        }
    }
}
