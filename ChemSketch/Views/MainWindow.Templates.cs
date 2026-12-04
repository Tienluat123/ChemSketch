using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private bool isUpdatingTemplates;
    private string chairEditorKey = "";
    private Guid? bracketEditorId;

    private void InitializeTemplates()
    {
        isUpdatingRingSizePicker = true;
        RingSizePicker.Items.Clear();
        for (var size = RingGeometry.MinimumSize; size <= RingGeometry.MaximumSize; size++)
            RingSizePicker.Items.Add(new ComboBoxItem { Content = size.ToString(), Tag = size.ToString() });
        RingSizePicker.SelectedIndex = 3;
        isUpdatingRingSizePicker = false;
        InitializeRingLibrary();
        Canvas.FunctionalGroupPlacementRequested += (_, request) => { viewModel.PlaceFunctionalGroup(request.Position, request.ParentId, request.KeepTool); UpdateView(); };
        Canvas.ProjectionPlacementRequested += (_, request) => { viewModel.PlaceProjection(request.Position, request.KeepTool); UpdateView(); };
        Canvas.ToggleAtomSelectionRequested += (_, id) => { viewModel.ToggleAtom(id); UpdateView(); };
        Canvas.AtomSetSelectionRequested += (_, ids) => { viewModel.SelectAtoms(ids); UpdateView(); };
        InitializeGroupLibrary();
        ProjectionPicker.SelectionChanged += (_, _) => { if (!isUpdatingTemplates && ProjectionPicker.SelectedIndex >= 0) { viewModel.SelectProjectionTool((ProjectionKind)ProjectionPicker.SelectedIndex); UpdateView(); } };
        ChairFaceInput.SelectionChanged += (_, _) => UpdateChairChoice(false);
        ChairRoleInput.SelectionChanged += (_, _) => UpdateChairChoice(true);
    }
    private void SelectGroupToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectGroupTool();
        UpdateView();
    }
    private void SelectProjectionToolClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SelectProjectionTool();
        UpdateView();
    }
    private void ExpandGroupClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SetGroupExpanded(true);
        StructureToolsButton.Flyout?.Hide();
        UpdateView();
    }
    private void CollapseGroupClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SetGroupExpanded(false);
        StructureToolsButton.Flyout?.Hide();
        UpdateView();
    }
    private void FlipChairClick(object? sender, RoutedEventArgs args)
    {
        viewModel.FlipChair();
        StructureToolsButton.Flyout?.Hide();
        UpdateView();
    }
    private void ApplyChairFaceClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SetChairFace((RingFace)ChairFaceInput.SelectedIndex);
        UpdateView();
    }
    private void ApplyBracketClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SetBracket((BracketKind)BracketKindInput.SelectedIndex, BracketRepeatInput.Text ?? "", (int)(BracketChargeInput.Value ?? 0));
        StructureToolsButton.Flyout?.Hide();
        UpdateView();
    }
    private void RemoveBracketClick(object? sender, RoutedEventArgs args)
    {
        viewModel.SetBracket(BracketKind.Square, "", 0, true);
        StructureToolsButton.Flyout?.Hide();
        UpdateView();
    }
    private void SelectBackAtomClick(object? sender, RoutedEventArgs args)
    {
        var projection = viewModel.Session.Document.Molecules.SelectMany(molecule => molecule.Projections).FirstOrDefault(item => item.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered && viewModel.SelectedAtomId is Guid id && item.AtomIds.Contains(id));
        if (projection is not null)
            viewModel.SelectAtom(projection.AtomIds[1]);
        StructureToolsButton.Flyout?.Hide();
        UpdateView();
    }
    private void UpdateChairChoice(bool fromRole)
    {
        if (isUpdatingTemplates || viewModel.SelectedChair is not { } ring || viewModel.SelectedBond is not { } bond)
            return;
        var anchor = ring.AtomIds.Contains(bond.StartAtomId) ? bond.StartAtomId : bond.EndAtomId;
        var axial = ChairGeometry.AxialFace(ring.Template, ring.AtomIds.ToList().IndexOf(anchor));
        isUpdatingTemplates = true;
        if (fromRole)
            ChairFaceInput.SelectedIndex = (int)(ChairRoleInput.SelectedIndex == 0 ? axial : axial == RingFace.Up ? RingFace.Down : RingFace.Up);
        else
            ChairRoleInput.SelectedIndex = (RingFace)ChairFaceInput.SelectedIndex == axial ? 0 : 1;
        isUpdatingTemplates = false;
    }
    private void UpdateTemplatesView()
    {
        Canvas.FunctionalGroup = viewModel.SelectedFunctionalGroup;
        Canvas.ProjectionKind = viewModel.SelectedProjection;
        GroupToolButton.IsChecked = viewModel.SelectedTool == CanvasTool.Group;
        ProjectionToolButton.IsChecked = viewModel.SelectedTool == CanvasTool.Projection;
        GroupOptionsPanel.IsVisible = viewModel.SelectedTool == CanvasTool.Group;
        ProjectionOptionsPanel.IsVisible = viewModel.SelectedTool == CanvasTool.Projection;
        StructureToolsButton.IsVisible = viewModel.SelectedTool == CanvasTool.Select && viewModel.SelectedAtomIds.Count > 0;
        ExpandGroupButton.IsEnabled = viewModel.SelectedChemicalGroup?.Collapsed == true;
        CollapseGroupButton.IsEnabled = viewModel.SelectedChemicalGroup?.Collapsed == false;
        FlipChairButton.IsEnabled = viewModel.SelectedChair is not null;
        SelectBackAtomButton.IsEnabled = viewModel.Session.Document.Molecules.SelectMany(molecule => molecule.Projections).Any(item => item.Kind is ProjectionKind.NewmanEclipsed or ProjectionKind.NewmanStaggered && viewModel.SelectedAtomId is Guid id && item.AtomIds.Contains(id));
        RemoveBracketButton.IsEnabled = viewModel.SelectedBracket is not null;
        if (bracketEditorId != viewModel.SelectedBracket?.Id)
        {
            bracketEditorId = viewModel.SelectedBracket?.Id;
            BracketKindInput.SelectedIndex = (int)(viewModel.SelectedBracket?.Kind ?? BracketKind.Square);
            BracketRepeatInput.Text = viewModel.SelectedBracket?.RepeatLabel ?? "";
            BracketChargeInput.Value = viewModel.SelectedBracket?.Charge ?? 0;
        }
        isUpdatingTemplates = true;
        UpdateGroupLibraryView();
        ProjectionPicker.SelectedIndex = (int)viewModel.SelectedProjection;
        isUpdatingTemplates = false;
        var ring = viewModel.SelectedChair;
        var bond = viewModel.SelectedBond;
        ChairSubstituentPanel.IsVisible = ring is not null && bond is not null;
        if (ring is not null && bond is not null)
        {
            var attachment = viewModel.Session.Document.Molecules.SelectMany(molecule => molecule.Substituents).FirstOrDefault(item => item.BondId == bond.Id && item.RingId == ring.Id);
            var key = bond.Id + "/" + ring.Template + "/" + attachment?.Face;
            if (chairEditorKey != key)
            {
                chairEditorKey = key;
                isUpdatingTemplates = true;
                ChairFaceInput.SelectedIndex = (int)(attachment?.Face ?? RingFace.Up);
                isUpdatingTemplates = false;
                UpdateChairChoice(false);
            }
        }
        else
            chairEditorKey = "";
        if (viewModel.SelectedTool == CanvasTool.Group)
            ToolHintLabel.Text = "Nhấp Atom để gắn nhóm, hoặc vùng trống để đặt. Giữ Shift để đặt tiếp.";
        if (viewModel.SelectedTool == CanvasTool.Projection)
            ToolHintLabel.Text = "Nhấp để đặt hình chiếu. ←/→ để xoay; giữ Shift để đặt tiếp.";
    }
}
