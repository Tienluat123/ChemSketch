using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.ViewModels;

namespace ChemSketch.Views.Inspectors;

public partial class BondInspectorView : UserControl
{
    private MainWindowViewModel? editor;
    private Bond? snapshot;
    private Bond? subject;
    private string chairKey = "";
    private bool updating;
    public event EventHandler? Applied;

    public BondInspectorView()
    {
        InitializeComponent();
        ChairFaceInput.SelectionChanged += (_, _) => UpdateChairChoice(false);
        ChairRoleInput.SelectionChanged += (_, _) => UpdateChairChoice(true);
        InitializeHelp();
    }

    public void Refresh(MainWindowViewModel viewModel)
    {
        editor = viewModel;
        var bond = viewModel.SelectedBond;
        IsVisible = bond is not null;
        if (bond is null) { snapshot = subject = null; chairKey = ""; return; }
        BondDirectionInput.IsVisible = bond.Kind == BondKind.Coordinate;
        if (!ReferenceEquals(subject, bond) || snapshot?.Id != bond.Id || snapshot.StereoLabel != bond.StereoLabel || snapshot.DirectionReversed != bond.DirectionReversed)
        {
            subject = bond;
            snapshot = bond.DeepClone();
            BondStereoInput.SelectedIndex = Array.IndexOf(new[] { "", "E", "Z", "cis", "trans" }, bond.StereoLabel);
            BondDirectionInput.IsChecked = bond.DirectionReversed;
        }
        var ring = viewModel.SelectedChair;
        ChairSubstituentPanel.IsVisible = ring is not null;
        if (ring is null) { chairKey = ""; return; }
        var attachment = viewModel.Session.Document.Molecules.SelectMany(molecule => molecule.Substituents)
            .FirstOrDefault(item => item.BondId == bond.Id && item.RingId == ring.Id);
        var key = bond.Id + "/" + ring.Template + "/" + attachment?.Face;
        if (chairKey == key) return;
        chairKey = key;
        updating = true;
        ChairFaceInput.SelectedIndex = (int)(attachment?.Face ?? RingFace.Up);
        updating = false;
        UpdateChairChoice(false);
    }

    private void UpdateChairChoice(bool fromRole)
    {
        if (updating || editor?.SelectedChair is not { } ring || editor.SelectedBond is not { } bond) return;
        var anchor = ring.AtomIds.Contains(bond.StartAtomId) ? bond.StartAtomId : bond.EndAtomId;
        var axial = ChairGeometry.AxialFace(ring.Template, ring.AtomIds.ToList().IndexOf(anchor));
        updating = true;
        if (fromRole)
            ChairFaceInput.SelectedIndex = (int)(ChairRoleInput.SelectedIndex == 0 ? axial : axial == RingFace.Up ? RingFace.Down : RingFace.Up);
        else
            ChairRoleInput.SelectedIndex = (RingFace)ChairFaceInput.SelectedIndex == axial ? 0 : 1;
        updating = false;
    }

    private void ApplyChairFaceClick(object? sender, RoutedEventArgs args) => editor?.SetChairFace((RingFace)ChairFaceInput.SelectedIndex);
    private void ApplyBondNotationClick(object? sender, RoutedEventArgs args)
    {
        if (editor is null) return;
        string[] labels = ["", "E", "Z", "cis", "trans"];
        editor.SetBondNotation(editor.SelectedBondKind, labels[Math.Max(0, BondStereoInput.SelectedIndex)], BondDirectionInput.IsChecked == true);
        Applied?.Invoke(this, EventArgs.Empty);
    }
}
