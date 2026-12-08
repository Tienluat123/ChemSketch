using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using ChemSketch.Domain.Chemistry;

namespace ChemSketch.Views;

public partial class MainWindow
{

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
        AtomEditorPanel.Applied += (_, _) => Canvas.Focus();
        BondEditorPanel.Applied += (_, _) => Canvas.Focus();
        BondKindPicker.SelectionChanged += (_, _) =>
        {
            if (isUpdatingEditingControls || BondKindPicker.SelectedIndex < 0)
                return;
            viewModel.SelectBondKind((BondKind)BondKindPicker.SelectedIndex);
        };
    }

    private void UpdateNotationView()
    {
        AtomEditorPanel.Refresh(viewModel);
        BondEditorPanel.Refresh(viewModel);
        isUpdatingEditingControls = true;
        try { BondKindPicker.SelectedIndex = (int)viewModel.SelectedBondKind; }
        finally { isUpdatingEditingControls = false; }
    }
}
