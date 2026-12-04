using Avalonia.Controls;
using Avalonia.Interactivity;
using ChemSketch.Infrastructure.Recovery;

namespace ChemSketch.Views;

public partial class RecoveryDialog : Window
{
    public RecoveryDialog() => InitializeComponent();
    public RecoveryDialog(RecoveryEntry draft) : this() => DraftDescription.Text = $"{(draft.OriginalPath is null ? draft.Document.Title : System.IO.Path.GetFileName(draft.OriginalPath))}\nBản nháp lúc {draft.SavedAt.ToLocalTime():g}";
    private void LaterClick(object? sender, RoutedEventArgs args) => Close(0);
    private void DiscardClick(object? sender, RoutedEventArgs args) => Close(2);
    private void RestoreClick(object? sender, RoutedEventArgs args) => Close(1);
}
