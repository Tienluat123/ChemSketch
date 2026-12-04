using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private Atom? notationSnapshot;
    private Guid? bondNotationId;

    private void InitializeNotation()
    {
        foreach (var element in ElementCatalog.All)
        {
            var button = new ToggleButton { Content = element.Symbol, Tag = element.Symbol };
            button.Classes.Add("choice");
            button.Classes.Add("paletteElement");
            ToolTip.SetTip(button, element.Symbol + " (#" + element.AtomicNumber + ")");
            button.Click += SelectElementClick;
            OtherElementsPanel.Children.Add(button);
        }
        ElementSearchInput.TextChanged += (_, _) =>
        {
            var filter = ElementSearchInput.Text?.Trim() ?? "";
            foreach (var button in OtherElementsPanel.Children.OfType<ToggleButton>())
            {
                var element = ElementCatalog.Find((string)button.Tag!)!.Value;
                button.IsVisible = filter.Length == 0 || element.Symbol.Contains(filter, StringComparison.OrdinalIgnoreCase) || element.AtomicNumber.ToString() == filter;
            }
        };
        AutoHydrogenInput.IsCheckedChanged += (_, _) => AtomHydrogenInput.IsEnabled = AutoHydrogenInput.IsChecked != true;
        BondKindPicker.SelectionChanged += (_, _) =>
        {
            if (isUpdatingEditingControls || BondKindPicker.SelectedIndex < 0)
                return;
            viewModel.SelectBondKind((BondKind)BondKindPicker.SelectedIndex);
            UpdateView();
        };
    }

    private void ApplyAtomNotationClick(object? sender, RoutedEventArgs args)
    {
        var element = ElementCatalog.Find(AtomElementInput.Text ?? "");
        if (element is null)
        {
            StatusLabel.Text = "Nhập ký hiệu nguyên tố hợp lệ.";
            return;
        }
        string[] stereo = ["", "R", "S", "r", "s"];
        var isotope = (int)(AtomIsotopeInput.Value ?? 0);
        var notation = new AtomNotation
        {
            IsotopeMass = isotope == 0 ? null : isotope,
            HydrogenCount = AutoHydrogenInput.IsChecked == true ? null : (int)(AtomHydrogenInput.Value ?? 0),
            ShowHydrogens = ShowHydrogenInput.IsChecked == true,
            UseIsotopeSymbol = IsotopeSymbolInput.IsChecked == true,
            LonePairCount = (int)(AtomLonePairInput.Value ?? 0),
            RadicalElectrons = (int)(AtomRadicalInput.Value ?? 0),
            PartialCharge = (PartialCharge)Math.Max(0, AtomPartialChargeInput.SelectedIndex),
            LabelKind = (AtomLabelKind)Math.Max(0, AtomLabelKindInput.SelectedIndex),
            QueryLabel = string.IsNullOrWhiteSpace(AtomQueryInput.Text) ? "R" : AtomQueryInput.Text.Trim(),
            StereoLabel = stereo[Math.Max(0, AtomStereoInput.SelectedIndex)]
        };
        viewModel.SetAtomNotation(element.Value, (int)(AtomChargeInput.Value ?? 0), notation);
        UpdateView();
        Canvas.Focus();
    }

    private void ApplyBondNotationClick(object? sender, RoutedEventArgs args)
    {
        string[] labels = ["", "E", "Z", "cis", "trans"];
        viewModel.SetBondNotation((BondKind)BondKindPicker.SelectedIndex, labels[Math.Max(0, BondStereoInput.SelectedIndex)], BondDirectionInput.IsChecked == true);
        UpdateView();
        Canvas.Focus();
    }

    private void UpdateNotationView()
    {
        Canvas.BondKind = viewModel.SelectedBondKind;
        var atom = viewModel.SelectedAtom;
        AtomEditorPanel.IsVisible = atom is not null;
        BondEditorPanel.IsVisible = viewModel.SelectedBond is not null;
        if (atom is not null && (notationSnapshot?.Id != atom.Id || notationSnapshot.Element != atom.Element
            || notationSnapshot.Charge != atom.Charge || notationSnapshot.Notation != atom.Notation))
        {
            notationSnapshot = atom.DeepClone();
            var notation = atom.Notation;
            AtomElementInput.Text = atom.Element.Symbol;
            AtomChargeInput.Value = atom.Charge;
            AtomIsotopeInput.Value = notation.IsotopeMass ?? 0;
            AutoHydrogenInput.IsChecked = !notation.HydrogenCount.HasValue;
            AtomHydrogenInput.Value = notation.HydrogenCount ?? HydrogenCalculator.Count(viewModel.Session.Document.Molecules.First(molecule => molecule.ContainsAtom(atom.Id)), atom);
            ShowHydrogenInput.IsChecked = notation.ShowHydrogens;
            IsotopeSymbolInput.IsChecked = notation.UseIsotopeSymbol;
            AtomLonePairInput.Value = notation.LonePairCount;
            AtomRadicalInput.Value = notation.RadicalElectrons;
            AtomPartialChargeInput.SelectedIndex = (int)notation.PartialCharge;
            AtomLabelKindInput.SelectedIndex = (int)notation.LabelKind;
            AtomQueryInput.Text = notation.QueryLabel;
            AtomStereoInput.SelectedIndex = Array.IndexOf(new[] { "", "R", "S", "r", "s" }, notation.StereoLabel);
        }
        if (atom is null)
            notationSnapshot = null;
        isUpdatingEditingControls = true;
        try
        {
            BondKindPicker.SelectedIndex = (int)viewModel.SelectedBondKind;
        }
        finally { isUpdatingEditingControls = false; }
        if (viewModel.SelectedBond is { } bond && bondNotationId != bond.Id)
        {
            bondNotationId = bond.Id;
            BondStereoInput.SelectedIndex = Array.IndexOf(new[] { "", "E", "Z", "cis", "trans" }, bond.StereoLabel);
            BondDirectionInput.IsChecked = bond.DirectionReversed;
        }
        if (viewModel.SelectedBond is null)
            bondNotationId = null;
    }
}
