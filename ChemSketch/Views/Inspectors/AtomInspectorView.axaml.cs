using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ChemSketch.Domain.Chemistry;
using ChemSketch.ViewModels;

namespace ChemSketch.Views.Inspectors;

public partial class AtomInspectorView : UserControl
{
    private MainWindowViewModel? editor;
    private Atom? snapshot;
    private Atom? subject;
    public event EventHandler? Applied;

    public AtomInspectorView()
    {
        InitializeComponent();
        AutoHydrogenInput.IsCheckedChanged += (_, _) => UpdateFields();
        AtomLabelKindInput.SelectionChanged += (_, _) => UpdateFields();
        InitializeHelp();
    }

    public void Refresh(MainWindowViewModel viewModel)
    {
        editor = viewModel;
        var atom = viewModel.SelectedAtom;
        IsVisible = atom is not null;
        if (atom is null) { snapshot = subject = null; return; }
        var molecule = viewModel.Session.Document.Molecules.First(molecule => molecule.ContainsAtom(atom.Id));
        var hydrogens = HydrogenCalculator.Count(molecule, atom);
        AutomaticHydrogenSummary.Text = $"{hydrogens} H";
        // Keep uncommitted input while only selection decoration or status changes.
        if (!ReferenceEquals(subject, atom) || snapshot?.Id != atom.Id || snapshot.Element != atom.Element || snapshot.Charge != atom.Charge || snapshot.Notation != atom.Notation)
        {
            subject = atom;
            snapshot = atom.DeepClone();
            var notation = atom.Notation;
            AtomElementInput.Text = atom.Element.Symbol;
            AtomChargeInput.Value = atom.Charge;
            AtomIsotopeInput.Value = notation.IsotopeMass ?? 0;
            AutoHydrogenInput.IsChecked = !notation.HydrogenCount.HasValue;
            AtomHydrogenInput.Value = notation.HydrogenCount ?? hydrogens;
            ShowHydrogenInput.IsChecked = notation.ShowHydrogens;
            IsotopeSymbolInput.IsChecked = notation.UseIsotopeSymbol;
            AtomLonePairInput.Value = notation.LonePairCount;
            AtomRadicalInput.Value = notation.RadicalElectrons;
            AtomPartialChargeInput.SelectedIndex = (int)notation.PartialCharge;
            AtomLabelKindInput.SelectedIndex = (int)notation.LabelKind;
            AtomQueryInput.Text = notation.QueryLabel;
            AtomStereoInput.SelectedIndex = Array.IndexOf(new[] { "", "R", "S", "r", "s" }, notation.StereoLabel);
        }
        UpdateFields();
    }

    private void UpdateFields()
    {
        AtomHydrogenInput.IsEnabled = AutoHydrogenInput.IsChecked != true;
        ManualHydrogenField.IsVisible = AutoHydrogenInput.IsChecked != true;
        AutomaticHydrogenSummary.IsVisible = AutoHydrogenInput.IsChecked == true;
        QueryLabelField.IsVisible = AtomLabelKindInput.SelectedIndex == (int)AtomLabelKind.Query;
    }

    private void ApplyAtomNotationClick(object? sender, RoutedEventArgs args)
    {
        if (editor is null) return;
        var element = ElementCatalog.Find(AtomElementInput.Text ?? "");
        if (element is null) { editor.ReportStatus("Nhập ký hiệu nguyên tố hợp lệ."); return; }
        string[] stereo = ["", "R", "S", "r", "s"];
        var isotope = (int)(AtomIsotopeInput.Value ?? 0);
        var notation = new AtomNotation
        {
            IsotopeMass = isotope == 0 ? null : isotope,
            HydrogenCount = AutoHydrogenInput.IsChecked == true ? null : (int)(AtomHydrogenInput.Value ?? 0),
            ShowHydrogens = ShowHydrogenInput.IsChecked == true, UseIsotopeSymbol = IsotopeSymbolInput.IsChecked == true,
            LonePairCount = (int)(AtomLonePairInput.Value ?? 0), RadicalElectrons = (int)(AtomRadicalInput.Value ?? 0),
            PartialCharge = (PartialCharge)Math.Max(0, AtomPartialChargeInput.SelectedIndex),
            LabelKind = (AtomLabelKind)Math.Max(0, AtomLabelKindInput.SelectedIndex),
            QueryLabel = string.IsNullOrWhiteSpace(AtomQueryInput.Text) ? "R" : AtomQueryInput.Text.Trim(),
            StereoLabel = stereo[Math.Max(0, AtomStereoInput.SelectedIndex)]
        };
        editor.SetAtomNotation(element.Value, (int)(AtomChargeInput.Value ?? 0), notation);
        Applied?.Invoke(this, EventArgs.Empty);
    }
}
