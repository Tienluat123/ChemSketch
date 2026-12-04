using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using ChemSketch.Controls;
using ChemSketch.Controls.Help;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private readonly List<(RingTemplateInfo Info, ToggleButton Button, RingTemplateThumbnail Preview)> ringLibraryButtons = new();
    private Flyout RingLibraryFlyout => (Flyout)RingTemplatePicker.Flyout!;

    private void InitializeRingLibrary()
    {
        foreach (var info in RingTemplateCatalog.All)
        {
            var preview = new RingTemplateThumbnail { Template = info.Template };
            var content = new StackPanel { Spacing = 4 };
            content.Children.Add(preview);
            content.Children.Add(new TextBlock { Text = info.Name, FontWeight = FontWeight.SemiBold, TextAlignment = TextAlignment.Center });
            var description = new TextBlock { Text = info.Description, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            description.Classes.Add("caption");
            content.Children.Add(description);
            var button = new ToggleButton { Content = content, Tag = info.Template };
            button.Classes.Add("choice");
            button.Classes.Add("ringTile");
            AutomationProperties.SetName(button, $"{info.Name} — {info.Description}");
            ChemistryHelp.Attach(button, ChemistryHelp.Ring(info.Template));
            button.Click += SelectRingTemplateClick;
            RingLibraryPanel.Children.Add(button);
            ringLibraryButtons.Add((info, button, preview));
        }

        RingLibrarySizePicker.Items.Add(new ComboBoxItem { Content = "Tất cả số Atom" });
        for (var size = RingGeometry.MinimumSize; size <= RingGeometry.MaximumSize; size++)
        {
            RingLibrarySizePicker.Items.Add(new ComboBoxItem { Content = $"{size} Atom", Tag = size });
        }
        RingLibrarySizePicker.SelectedIndex = 0;
        RingSearchInput.TextChanged += (_, _) => FilterRingLibrary();
        RingLibrarySizePicker.SelectionChanged += (_, _) => FilterRingLibrary();
        RingLibraryFlyout.Opened += (_, _) => RingSearchInput.Focus();
        if (RingLibraryFlyout.Content is Control library)
        {
            library.AddHandler(KeyDownEvent, (_, args) =>
            {
                if (args.Key == Key.Escape)
                {
                    RingLibraryFlyout.Hide();
                    Canvas.Focus();
                    args.Handled = true;
                }
            }, RoutingStrategies.Tunnel);
        }
        FilterRingLibrary();
    }

    private void SelectRingTemplateClick(object? sender, RoutedEventArgs args)
    {
        if (sender is not ToggleButton { Tag: RingTemplate template })
        {
            return;
        }
        viewModel.SelectRingTemplate(template);
        if (template == RingTemplate.Polygon && (RingLibrarySizePicker.SelectedItem as ComboBoxItem)?.Tag is int size)
        {
            viewModel.SelectRingSize(size);
        }
        RingLibraryFlyout.Hide();
        UpdateView();
        Canvas.Focus();
    }

    private void FilterRingLibrary()
    {
        var search = RingSearchInput.Text?.Trim() ?? "";
        var size = (RingLibrarySizePicker.SelectedItem as ComboBoxItem)?.Tag as int?;
        var count = 0;
        foreach (var (info, button, preview) in ringLibraryButtons)
        {
            var text = $"{info.Template} {info.Name} {info.Description}";
            button.IsVisible = (size is null || info.AtomCount is null || info.AtomCount == size)
                && text.Contains(search, StringComparison.OrdinalIgnoreCase);
            preview.RingSize = info.Size ?? size ?? viewModel.SelectedRingSize;
            if (button.IsVisible)
            {
                count++;
            }
        }
        RingResultCountLabel.Text = count == 0 ? "Không tìm thấy mẫu Ring phù hợp." : $"{count} mẫu Ring";
    }

    private void UpdateRingLibraryView()
    {
        var selected = RingTemplateCatalog.Get(viewModel.SelectedRingTemplate);
        RingTemplateLabel.Text = selected.Name;
        ChemistryHelp.Attach(RingTemplatePicker, ChemistryHelp.Ring(selected.Template));
        foreach (var (info, button, _) in ringLibraryButtons)
        {
            button.IsChecked = info.Template == selected.Template;
        }
        FilterRingLibrary();
        if (viewModel.SelectedTool != CanvasTool.Ring)
        {
            RingLibraryFlyout.Hide();
        }
    }
}
