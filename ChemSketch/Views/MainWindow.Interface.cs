using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private Guid? inspectorSubjectId;
    private bool inspectorWasVisible;
    private bool selectionVisibilityQueued;

    private void InitializeInterface()
    {
        foreach (var button in new[] { FileMenuButton, LayoutMenuButton, RingTemplatePicker,
            FunctionalGroupPicker, OtherElementsButton, StructureToolsButton })
        {
            if (button.Flyout is not { } flyout)
                continue;
            flyout.Opened += (_, _) => button.Classes.Set("menuOpen", true);
            flyout.Closed += (_, _) => button.Classes.Set("menuOpen", false);
        }
        StatusLabel.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBlock.TextProperty)
            {
                ToolTip.SetTip(StatusLabel, StatusLabel.Text);
            }
        };
        AutoHydrogenInput.IsCheckedChanged += (_, _) => UpdateFieldVisibility();
        AtomLabelKindInput.SelectionChanged += (_, _) => UpdateFieldVisibility();
        SizeChanged += (_, _) => QueueSelectionVisibility();
        Canvas.AddHandler(PointerReleasedEvent, (_, _) =>
        {
            if (!Canvas.IsPanMode)
            {
                QueueSelectionVisibility();
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void UpdateFieldVisibility()
    {
        ManualHydrogenField.IsVisible = AutoHydrogenInput.IsChecked != true;
        AutomaticHydrogenSummary.IsVisible = AutoHydrogenInput.IsChecked == true;
        QueryLabelField.IsVisible = AtomLabelKindInput.SelectedIndex == (int)AtomLabelKind.Query;
    }

    private void UpdateInterfaceView()
    {
        var atom = viewModel.SelectedAtom;
        var bond = viewModel.SelectedBond;
        var item = viewModel.SelectedDiagramItem;
        if (atom is not null)
        {
            InspectorTitleLabel.Text = "Thuộc tính Atom";
            InspectorDescriptionLabel.Text = $"{atom.Element.Symbol} / số hiệu nguyên tử {atom.Element.AtomicNumber}";
            var molecule = viewModel.Session.Document.Molecules.First(candidate => candidate.ContainsAtom(atom.Id));
            AutomaticHydrogenSummary.Text = $"{HydrogenCalculator.Count(molecule, atom)} H";
        }
        else if (bond is not null)
        {
            InspectorTitleLabel.Text = "Thuộc tính Bond";
            InspectorDescriptionLabel.Text = bond.Kind == BondKind.Covalent ? $"Bond Covalent / {bond.Order}" : $"Bond {bond.Kind}";
        }
        else if (item is not null)
        {
            InspectorTitleLabel.Text = item.Kind == DiagramItemKind.Text ? "Văn bản" : item.IsElectronFlow ? "Mũi tên cơ chế" : "Mũi tên phản ứng";
            InspectorDescriptionLabel.Text = item.Kind == DiagramItemKind.Text ? "Sửa chú thích đang chọn" : item.IsElectronFlow ? "Biểu diễn chuyển electron" : "Reagents và điều kiện phản ứng";
        }
        BondDirectionInput.IsVisible = bond?.Kind == BondKind.Coordinate;
        UpdateFieldVisibility();
        var visible = AtomEditorPanel.IsVisible || BondEditorPanel.IsVisible || DiagramEditorPanel.IsVisible;
        InspectorDock.IsVisible = visible;
        var subjectId = atom?.Id ?? bond?.Id ?? item?.Id;
        if (visible != inspectorWasVisible || subjectId != inspectorSubjectId)
        {
            inspectorWasVisible = visible;
            inspectorSubjectId = subjectId;
            QueueSelectionVisibility();
        }
    }

    private void QueueSelectionVisibility()
    {
        if (selectionVisibilityQueued || !InspectorDock.IsVisible)
        {
            return;
        }

        selectionVisibilityQueued = true;
        // Wait for the inspector column to receive its final size before panning.
        Dispatcher.UIThread.Post(() =>
        {
            selectionVisibilityQueued = false;
            if (!InspectorDock.IsVisible || Canvas.IsInteracting)
            {
                return;
            }

            Point2D? point = viewModel.SelectedAtom?.Position;
            if (viewModel.SelectedBond is { } bond)
            {
                var molecule = viewModel.Session.Document.Molecules.First(candidate => candidate.ContainsBond(bond.Id));
                var start = molecule.Atoms.First(atom => atom.Id == bond.StartAtomId).Position;
                var end = molecule.Atoms.First(atom => atom.Id == bond.EndAtomId).Position;
                point = new((start.X + end.X) / 2, (start.Y + end.Y) / 2);
            }
            if (viewModel.SelectedDiagramItem is { } item)
            {
                point = item.Kind is DiagramItemKind.Text or DiagramItemKind.Plus ? item.Start
                    : new((item.Start.X + item.End.X) / 2, (item.Start.Y + item.End.Y) / 2);
            }

            if (point is Point2D position)
            {
                Canvas.EnsureDocumentPointVisible(position);
            }
        }, DispatcherPriority.Background);
    }
}
