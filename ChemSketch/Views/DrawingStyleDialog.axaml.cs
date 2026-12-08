using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ChemSketch.Controls.Help;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Export;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Views;

public partial class DrawingStyleDialog : Window
{
    private readonly ChemicalDocument document;
    private readonly ChemicalDocument sample;
    private DrawingStyle baseStyle;
    private bool loading;

    public DrawingStyleDialog() : this(new ChemicalDocument(Guid.NewGuid(), "Minh họa"), DrawingStyle.Default) { }

    public DrawingStyleDialog(ChemicalDocument document, DrawingStyle appearance)
    {
        this.document = document.DeepClone();
        sample = CreateSample();
        baseStyle = appearance;
        InitializeComponent();
        var presets = DrawingStyle.Presets.ToList();
        if (!presets.Contains(appearance)) presets.Add(appearance);
        PresetInput.ItemsSource = presets;
        AtomFontInput.ItemsSource = TextFontInput.ItemsSource = DrawingStyle.Fonts;
        LoadStyle(appearance);
        PresetInput.SelectedItem = appearance;
        PresetInput.SelectionChanged += (_, _) =>
        {
            if (PresetInput.SelectedItem is DrawingStyle selected) { LoadStyle(selected); UpdatePreview(); }
        };
        AtomFontInput.SelectionChanged += (_, _) => UpdatePreview();
        TextFontInput.SelectionChanged += (_, _) => UpdatePreview();
        FontSizeInput.ValueChanged += (_, _) => UpdatePreview();
        ThicknessInput.ValueChanged += (_, _) => UpdatePreview();
        SpacingInput.ValueChanged += (_, _) => UpdatePreview();
        ColorsInput.IsCheckedChanged += (_, _) => UpdatePreview();
        GridInput.IsCheckedChanged += (_, _) => UpdatePreview();
        SampleInput.IsCheckedChanged += (_, _) => UpdatePreview();
        SampleInput.IsEnabled = document.Molecules.Count > 0 || document.DiagramItems.Count > 0;
        UpdatePreview();
    }

    private void LoadStyle(DrawingStyle style)
    {
        loading = true;
        baseStyle = style;
        AtomFontInput.SelectedItem = style.AtomFont;
        TextFontInput.SelectedItem = style.TextFont;
        FontSizeInput.Value = (decimal)style.AtomFontSize;
        ThicknessInput.Value = (decimal)style.BondThickness;
        SpacingInput.Value = (decimal)style.BondSpacing;
        ColorsInput.IsChecked = style.ColorElements;
        GridInput.IsChecked = style.ShowGrid;
        loading = false;
    }

    private DrawingStyle ReadStyle()
    {
        if (FontSizeInput.Value is null || ThicknessInput.Value is null || SpacingInput.Value is null)
            throw new InvalidOperationException("Nhập đủ cỡ chữ, độ dày và khoảng cách nét.");
        var style = baseStyle with
        {
            AtomFont = (string)AtomFontInput.SelectedItem!, TextFont = (string)TextFontInput.SelectedItem!,
            AtomFontSize = (double)FontSizeInput.Value.Value,
            BondThickness = (double)ThicknessInput.Value.Value, BondSpacing = (double)SpacingInput.Value.Value,
            ColorElements = ColorsInput.IsChecked == true, ShowGrid = GridInput.IsChecked == true
        };
        style.Validate();
        return style == baseStyle ? style : style with { Name = "Tùy chỉnh" };
    }

    private void UpdatePreview()
    {
        if (loading) return;
        try
        {
            var style = ReadStyle();
            StylePreview.Content = DocumentImageExporter.CreateVisual(SampleInput.IsChecked == true ? sample : document, false, style);
            StyleStatus.Text = style.Name + " · Giữ trong phiên làm việc hiện tại.";
            StyleStatus.Classes.Set("error", false);
            ApplyButton.IsEnabled = true;
        }
        catch (Exception error)
        {
            StyleStatus.Text = error.Message;
            StyleStatus.Classes.Set("error", true);
            ApplyButton.IsEnabled = false;
        }
    }

    private void ApplyClick(object? sender, RoutedEventArgs args)
    {
        try { Close(ReadStyle()); }
        catch (Exception) { UpdatePreview(); }
    }
    private void CancelClick(object? sender, RoutedEventArgs args) => Close();

    private static ChemicalDocument CreateSample()
    {
        var molecule = ChemistryHelpExamples.RingMolecule(RingTemplate.Benzene);
        foreach (var (index, element) in new[] { (0, Element.Oxygen), (3, Element.Nitrogen) })
        {
            var anchor = molecule.Atoms[index];
            var atom = molecule.AddAtom(element, new(anchor.Position.X * 1.85, anchor.Position.Y * 1.85));
            molecule.AddBond(anchor.Id, atom.Id);
        }
        var result = ChemistryHelpExamples.Document(molecule);
        result.AddDiagramItem(new DiagramItem(Guid.NewGuid(), DiagramItemKind.Text, new(-100, 140), new(-100, 140), "Xác định các nhóm chức."));
        return result;
    }
}
