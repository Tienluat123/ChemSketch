using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ChemSketch.Views;

public partial class UnsavedChangesDialog : Window
{
    public UnsavedChangesDialog()
    {
        InitializeComponent();
    }

    private void CancelClick(object? sender, RoutedEventArgs args) => Close(false);

    private void OpenWithoutSavingClick(object? sender, RoutedEventArgs args) => Close(true);
}
