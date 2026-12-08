using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.ViewModels;

namespace ChemSketch.Views.Inspectors;

public partial class DiagramInspectorView : UserControl
{
    private MainWindowViewModel? editor;
    private DiagramItem? snapshot;
    private DiagramItem? subject;
    public event EventHandler? Applied;
    public DiagramInspectorView() => InitializeComponent();

    public void Refresh(MainWindowViewModel viewModel)
    {
        editor = viewModel;
        var item = viewModel.SelectedDiagramItem;
        IsVisible = item is not null && item.Kind != DiagramItemKind.Plus;
        if (item is null) { snapshot = subject = null; return; }
        DiagramArrowFields.IsVisible = item.Kind is DiagramItemKind.Arrow or DiagramItemKind.EquilibriumArrow;
        DiagramTextFields.IsVisible = item.Kind == DiagramItemKind.Text;
        MechanismFields.IsVisible = item.IsElectronFlow;
        if (!ReferenceEquals(subject, item) || snapshot?.Id != item.Id || snapshot.Kind != item.Kind || snapshot.Text != item.Text
            || snapshot.AboveText != item.AboveText || snapshot.BelowText != item.BelowText || snapshot.Bend != item.Bend)
        {
            subject = item;
            snapshot = item.DeepClone();
            DiagramTextInput.Text = item.Text;
            DiagramAboveInput.Text = item.AboveText;
            DiagramBelowInput.Text = item.BelowText;
            MechanismBendInput.Value = (decimal)item.Bend;
        }
        if (!item.IsElectronFlow) return;
        MechanismDescriptionLabel.Text = item.Kind == DiagramItemKind.ElectronPairArrow
            ? "Đầu đầy biểu diễn chuyển một cặp electron (2e⁻)." : "Đầu móc fishhook biểu diễn chuyển một electron (1e⁻).";
        string Link(DiagramAnchor? anchor) => anchor is null ? "tự do" : anchor.Kind == DiagramAnchorKind.Atom ? "Atom" : "Bond";
        MechanismAttachmentLabel.Text = $"Điểm đầu: {Link(item.StartAnchor)} · Điểm cuối: {Link(item.EndAnchor)}";
        DetachMechanismButton.IsEnabled = item.StartAnchor is not null || item.EndAnchor is not null;
    }

    private void ApplyDiagramClick(object? sender, RoutedEventArgs args)
    {
        if (editor?.SelectedDiagramItem is not { } selected) return;
        var edited = selected.DeepClone();
        if (selected.IsElectronFlow) edited.Bend = (double)(MechanismBendInput.Value ?? .35m);
        edited.Text = DiagramTextInput.Text ?? "";
        edited.AboveText = DiagramAboveInput.Text ?? "";
        edited.BelowText = DiagramBelowInput.Text ?? "";
        editor.EditDiagramItem(edited);
        Applied?.Invoke(this, EventArgs.Empty);
    }
    private void FlipMechanismClick(object? sender, RoutedEventArgs args)
    {
        if (editor?.SelectedDiagramItem is not { IsElectronFlow: true } item) return;
        var edited = item.DeepClone();
        edited.Bend = -(double)(MechanismBendInput.Value ?? (decimal)item.Bend);
        editor.EditDiagramItem(edited);
    }
    private void DetachMechanismClick(object? sender, RoutedEventArgs args)
    {
        if (editor?.SelectedDiagramItem is not { IsElectronFlow: true } item) return;
        var edited = MechanismGeometry.Resolve(editor.Session.Document, item);
        edited.StartAnchor = edited.EndAnchor = null;
        editor.EditDiagramItem(edited);
    }
}
