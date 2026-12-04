using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Media;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Controls.Help;
using ChemSketch.Input;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private readonly List<(FunctionalGroupInfo Info, ToggleButton Button)> groupLibraryButtons = new();
    private Flyout GroupLibraryFlyout => (Flyout)FunctionalGroupPicker.Flyout!;

    private void InitializeGroupLibrary()
    {
        foreach (var info in FunctionalGroupCatalog.All.OrderBy(info => info.Category, StringComparer.Ordinal)
            .ThenBy(info => info.Name, StringComparer.Ordinal))
        {
            var content = new StackPanel { Spacing = 4 };
            content.Children.Add(new TextBlock { Text = info.Alias, FontWeight = FontWeight.SemiBold });
            var name = new TextBlock { Text = info.Name, TextTrimming = TextTrimming.CharacterEllipsis };
            name.Classes.Add("caption");
            content.Children.Add(name);
            var button = new ToggleButton { Content = content, Tag = info.Kind };
            button.Classes.Add("choice");
            button.Classes.Add("groupTile");
            AutomationProperties.SetName(button, $"{info.Alias} — {info.Name}");
            ChemistryHelp.Attach(button, ChemistryHelp.Group(info.Kind));
            button.Click += SelectFunctionalGroupClick;
            groupLibraryButtons.Add((info, button));
            GroupLibraryPanel.Children.Add(button);
        }

        GroupCategoryPicker.Items.Add(new ComboBoxItem { Content = "Tất cả" });
        foreach (var category in FunctionalGroupCatalog.All.Select(info => info.Category).Distinct()
            .OrderBy(category => category, StringComparer.Ordinal))
        {
            GroupCategoryPicker.Items.Add(new ComboBoxItem { Content = category, Tag = category });
        }
        GroupCategoryPicker.SelectedIndex = 0;
        GroupSearchInput.TextChanged += (_, _) => FilterGroupLibrary();
        GroupCategoryPicker.SelectionChanged += (_, _) => FilterGroupLibrary();
        GroupLibraryFlyout.Opened += (_, _) => GroupSearchInput.Focus();
        if (GroupLibraryFlyout.Content is Control library)
        {
            library.AddHandler(KeyDownEvent, (_, args) =>
            {
                if (args.Key == Key.Escape)
                {
                    GroupLibraryFlyout.Hide();
                    Canvas.Focus();
                    args.Handled = true;
                }
            }, RoutingStrategies.Tunnel);
        }
        FilterGroupLibrary();
    }

    private void SelectFunctionalGroupClick(object? sender, RoutedEventArgs args)
    {
        if (sender is not ToggleButton { Tag: FunctionalGroupKind kind })
        {
            return;
        }

        viewModel.SelectGroupTool(kind);
        GroupLibraryFlyout.Hide();
        UpdateView();
        Canvas.Focus();
    }

    private void FilterGroupLibrary()
    {
        var search = NormalizeGroupSearch(GroupSearchInput.Text ?? "");
        var category = (GroupCategoryPicker.SelectedItem as ComboBoxItem)?.Tag as string;
        var count = 0;
        foreach (var (info, button) in groupLibraryButtons)
        {
            var text = NormalizeGroupSearch($"{info.Kind} {info.Alias} {info.Name}");
            button.IsVisible = (category is null || category == info.Category) && text.Contains(search, StringComparison.OrdinalIgnoreCase);
            if (button.IsVisible)
            {
                count++;
            }
        }
        GroupResultCountLabel.Text = count == 0 ? "Không tìm thấy Group phù hợp." : $"{count} Group";
    }

    private static string NormalizeGroupSearch(string text) => string.Concat(text.Trim().Select(character =>
    {
        var subscript = "₀₁₂₃₄₅₆₇₈₉".IndexOf(character);
        return subscript >= 0 ? (char)('0' + subscript) : character;
    }));

    private void UpdateGroupLibraryView()
    {
        var selected = FunctionalGroupCatalog.Get(viewModel.SelectedFunctionalGroup);
        FunctionalGroupLabel.Text = $"{selected.Alias} — {selected.Name}";
        ChemistryHelp.Attach(FunctionalGroupPicker, ChemistryHelp.Group(selected.Kind));
        foreach (var (info, button) in groupLibraryButtons)
        {
            button.IsChecked = info.Kind == selected.Kind;
        }
        if (viewModel.SelectedTool != CanvasTool.Group)
        {
            GroupLibraryFlyout.Hide();
        }
    }
}
