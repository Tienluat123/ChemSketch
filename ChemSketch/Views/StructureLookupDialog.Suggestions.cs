using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using ChemSketch.Application.Documents;
using ChemSketch.Infrastructure.Lookup;

namespace ChemSketch.Views;

public partial class StructureLookupDialog
{
    private CancellationTokenSource? pendingSuggestions;
    private IReadOnlyList<StructureLookupEntry> recent = Array.Empty<StructureLookupEntry>();

    private async void ScheduleSuggestions()
    {
        pendingSuggestions?.Cancel();
        using var cancellation = new CancellationTokenSource();
        pendingSuggestions = cancellation;
        var query = (NameInput.Text ?? "").Trim();
        try
        {
            if (query.Length == 0)
            {
                ShowRecent();
                return;
            }
            var immediate = LocalSuggestions(query);
            SetSuggestions(immediate);
            SuggestionHeading.Text = "Gợi ý tên chất";
            if (query.Length < 2 || query.Length > 200 || long.TryParse(query, out _))
            {
                SuggestionStatus.Text = query.Length < 2 ? "Gõ ít nhất 2 ký tự để tìm tên gần đúng." : "Bấm Tra cứu để tìm trực tiếp bằng tên hoặc CID.";
                return;
            }
            SuggestionStatus.Text = "Đang tìm tên gần đúng…";
            await Task.Delay(350, cancellation.Token);
            var remote = await suggestionProvider.SuggestAsync(query, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (closed || pendingSuggestions != cancellation || query != (NameInput.Text ?? "").Trim())
                return;
            var combined = immediate.Concat(remote).DistinctBy(item => item.Query, StringComparer.OrdinalIgnoreCase).Take(8).ToArray();
            SetSuggestions(combined);
            SuggestionStatus.Text = combined.Length == 0
                ? "Chưa có gợi ý. Thử tên khác hoặc tra trực tiếp bằng CID."
                : "Chọn tên để xem hình. ↑/↓ chọn, Enter xem.";
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (!closed && pendingSuggestions == cancellation)
                SuggestionStatus.Text = "Chưa lấy được gợi ý online. Bạn vẫn có thể tra tên/CID trực tiếp.";
        }
        finally
        {
            if (pendingSuggestions == cancellation)
                pendingSuggestions = null;
        }
    }

    private void ShowRecent()
    {
        SuggestionHeading.Text = "Chất đã thêm gần đây";
        SetSuggestions(recent.Select(RecentSuggestion).ToArray());
        SuggestionStatus.Text = recent.Count == 0
            ? "Gõ tên English, tên Việt thông dụng hoặc CID. Ví dụ: axit axetic, aspirin."
            : "Chọn để tra lại. Lịch sử chỉ lưu trên máy này.";
        ClearHistoryButton.IsEnabled = recent.Count > 0;
    }

    private static StructureSuggestion RecentSuggestion(StructureLookupEntry entry) =>
        new(entry.Name, entry.Cid.ToString(), $"{entry.Formula} · CID {entry.Cid} · Đã thêm");

    private StructureSuggestion[] LocalSuggestions(string query) => recent
        .Where(entry => entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
            || entry.Cid.ToString().StartsWith(query, StringComparison.Ordinal))
        .Select(RecentSuggestion).Concat(CompoundNameAliases.Suggest(query))
        .DistinctBy(item => item.Query, StringComparer.OrdinalIgnoreCase).Take(8).ToArray();

    private void SetSuggestions(IReadOnlyList<StructureSuggestion> items)
    {
        Suggestions.ItemsSource = items;
        Suggestions.SelectedIndex = -1;
    }

    private async void SuggestionPointerReleased(object? sender, PointerReleasedEventArgs args)
    {
        if (args.InitialPressMouseButton == MouseButton.Left && args.Source is Visual source
            && (source is ListBoxItem || source.GetVisualAncestors().OfType<ListBoxItem>().Any())
            && Suggestions.SelectedItem is StructureSuggestion suggestion)
        {
            args.Handled = true;
            await SearchAsync(suggestion.Query);
        }
    }

    private async void SuggestionKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key == Key.Enter && Suggestions.SelectedItem is StructureSuggestion suggestion)
        {
            args.Handled = true;
            await SearchAsync(suggestion.Query);
        }
        else if (args.Key == Key.Escape)
        {
            args.Handled = true;
            NameInput.Focus();
        }
    }

    private async void ClearHistoryClick(object? sender, RoutedEventArgs args)
    {
        try
        {
            await history.ClearAsync();
            recent = Array.Empty<StructureLookupEntry>();
            ClearHistoryButton.IsEnabled = false;
            if (!closed)
                ScheduleSuggestions();
        }
        catch (Exception)
        {
            if (!closed)
                SuggestionStatus.Text = "Chưa xóa được lịch sử trên máy. Hãy thử lại.";
        }
    }
}
